using System.Text;
using Cherub.Core.Abstractions;
using Cherub.Core.Conversation;
using Cherub.Core.Tools;
using Cherub.Shomer;
using Cherub.Vfs;

namespace Cherub.Tools.Maaseh;

/// <summary>
/// Command execution as <c>shell_run</c>. The broadest capability the agent has — anything the
/// operator's account can do — so it is classified <see cref="ToolRisk.Executing"/> and its
/// standing grants are filed per program: saying yes to <c>git</c> forever must not be saying yes
/// to <c>rm</c> forever.
/// </summary>
public sealed class ShellRunTool : ITool, IWarded
{
    public const string ToolName = "shell_run";

    private const string Properties = """
        {
          "command": { "type": "string", "description": "The command line to run, interpreted by the host's shell." },
          "mount": { "type": "string", "description": "Virtual mount name to run in, such as 'work'. Defaults to the first mount." },
          "timeoutSeconds": { "type": "integer", "description": "How long to allow before the command is killed. Optional." }
        }
        """;

    private readonly IMaasehRunner _runner;
    private readonly Func<string?>? _caveat;

    /// <param name="caveat">
    /// Extra text appended to the consent preview when it returns something — used to warn that a
    /// command will not see changes still sitting unaccepted in the working copy. A callback
    /// rather than a dependency, so this tool stays ignorant of what a working copy is.
    /// </param>
    public ShellRunTool(IMaasehRunner runner, Func<string?>? caveat = null)
    {
        _runner = runner ?? throw new ArgumentNullException(nameof(runner));
        _caveat = caveat;
    }

    public ToolSchema Schema { get; } = ToolSchema.Create(
        ToolName,
        "Run a shell command in the project directory and return its output. The operator is "
        + "asked before anything runs, so prefer the file and search tools when they can answer "
        + "the question, and keep commands short and single-purpose so consent is meaningful.",
        Properties,
        "command");

    public ShomerRequest? Describe(ToolInvocation invocation)
    {
        var command = invocation.GetString("command");
        if (string.IsNullOrWhiteSpace(command))
        {
            return null;
        }

        var mount = invocation.GetString("mount");
        var where = string.IsNullOrWhiteSpace(mount) ? "the project directory" : $"/{mount.Trim('/')}";
        var caveat = _caveat?.Invoke();

        return new ShomerRequest(
            ToolName,
            ToolRisk.Executing,
            command.Trim(),
            $"{command.Trim()}\n\n(runs in {where}){(caveat is null ? string.Empty : $"\n{caveat}")}",
            $"{ToolName}:{ProgramOf(command)}");
    }

    public async Task<ToolOutcome> InvokeAsync(
        ToolInvocation invocation,
        CancellationToken cancellationToken = default)
    {
        var command = invocation.GetString("command");
        if (string.IsNullOrWhiteSpace(command))
        {
            return ToolOutcome.Error(invocation.Id, "The 'command' argument is required.");
        }

        TimeSpan? timeout = int.TryParse(invocation.GetString("timeoutSeconds"), out var seconds) && seconds > 0
            ? TimeSpan.FromSeconds(seconds)
            : null;

        try
        {
            var result = await _runner.RunAsync(
                new MaasehRequest(command.Trim(), invocation.GetString("mount") ?? string.Empty, timeout),
                cancellationToken);

            return ToolOutcome.Ok(invocation.Id, Report(result));
        }
        catch (VfsException ex)
        {
            return ToolOutcome.Error(invocation.Id, ex.Message);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Never surface ex.Message: it would carry the host path this layer exists to hide.
            return ToolOutcome.Error(invocation.Id, "The command could not be started.");
        }
    }

    /// <summary>
    /// A failed command is reported as a successful tool call carrying a non-zero exit code. The
    /// tool did its job; the command is what failed, and the model needs the output to see why.
    /// </summary>
    private static string Report(MaasehResult result)
    {
        var report = new StringBuilder();
        report.AppendLine(result.TimedOut ? "timed out and was killed" : $"exit {result.ExitCode}");

        if (result.Output.Length > 0)
        {
            report.AppendLine(result.Output.TrimEnd());
        }

        if (result.Error.Length > 0)
        {
            report.AppendLine("--- stderr ---").AppendLine(result.Error.TrimEnd());
        }

        if (result.Output.Length == 0 && result.Error.Length == 0)
        {
            report.AppendLine("(no output)");
        }

        if (result.Truncated)
        {
            report.AppendLine("(output was truncated — rerun narrowed, or write it to a file and read that)");
        }

        return report.ToString().TrimEnd();
    }

    /// <summary>
    /// The program a command line invokes, used to keep a standing grant narrow. Quotes are
    /// stripped so <c>"my tool" --flag</c> does not file itself under a different key each time.
    /// </summary>
    internal static string ProgramOf(string command)
    {
        var trimmed = command.AsSpan().TrimStart();
        if (trimmed.IsEmpty)
        {
            return "?";
        }

        if (trimmed[0] is '"' or '\'')
        {
            var close = trimmed[1..].IndexOf(trimmed[0]);
            if (close >= 0)
            {
                return trimmed[1..(close + 1)].ToString();
            }
        }

        var end = trimmed.IndexOfAny(' ', '\t', '\n');
        var program = end < 0 ? trimmed : trimmed[..end];

        return program.IsEmpty ? "?" : program.ToString();
    }
}
