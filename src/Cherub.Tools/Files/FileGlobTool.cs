using System.Text;
using Cherub.Core.Abstractions;
using Cherub.Core.Conversation;
using Cherub.Core.Tools;
using Cherub.Vfs;

namespace Cherub.Tools.Files;

/// <summary>
/// Finding files by name as <c>fs_glob</c>. Read-only, so it never reaches the watchman: an agent
/// that has to ask permission to look around learns to stop looking.
/// </summary>
public sealed class FileGlobTool : ITool
{
    public const string ToolName = "fs_glob";

    private const string Properties = """
        {
          "pattern": { "type": "string", "description": "Glob such as '*.cs', 'src/**/*.json' or 'Program.cs'. Unanchored patterns match anywhere in the path; start with '/' to anchor at a mount root." },
          "path": { "type": "string", "description": "Virtual directory to search below. Defaults to '/', which covers every mount." }
        }
        """;

    private readonly Meraglim _scouts;

    public FileGlobTool(Meraglim scouts) =>
        _scouts = scouts ?? throw new ArgumentNullException(nameof(scouts));

    public ToolSchema Schema { get; } = ToolSchema.Create(
        ToolName,
        "List files whose virtual path matches a glob. Use this to find a file before reading it "
        + "rather than guessing at its path. Build output and dependency directories are skipped.",
        Properties,
        "pattern");

    public async Task<ToolOutcome> InvokeAsync(
        ToolInvocation invocation,
        CancellationToken cancellationToken = default)
    {
        var pattern = invocation.GetString("pattern");
        if (string.IsNullOrWhiteSpace(pattern))
        {
            return ToolOutcome.Error(invocation.Id, "The 'pattern' argument is required.");
        }

        var root = invocation.GetString("path");

        try
        {
            var found = await _scouts.GlobAsync(
                pattern, string.IsNullOrWhiteSpace(root) ? "/" : root, cancellationToken);

            if (found.Items.Count == 0)
            {
                return ToolOutcome.Ok(
                    invocation.Id,
                    $"No files match '{pattern}'. Try fs_list to see what is actually there.");
            }

            var report = new StringBuilder();
            foreach (var path in found.Items)
            {
                report.AppendLine(path.Canonical);
            }

            if (found.Truncated)
            {
                report.Append($"(stopped at {found.Items.Count} matches — narrow the pattern for the rest)");
            }

            return ToolOutcome.Ok(invocation.Id, report.ToString().TrimEnd());
        }
        catch (VfsException ex)
        {
            return ToolOutcome.Error(invocation.Id, ex.Message);
        }
        catch (ArgumentException ex)
        {
            return ToolOutcome.Error(invocation.Id, $"'{pattern}' is not a usable glob: {ex.Message}");
        }
    }
}
