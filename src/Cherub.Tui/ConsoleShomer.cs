using Cherub.Shomer;

namespace Cherub.Tui;

/// <summary>
/// The watchman with a human behind it: renders the request and reads the operator's answer.
/// Silence is a refusal — a prompt nobody answers within <see cref="DefaultPatience"/> declines,
/// so walking away from a running agent is safe rather than merely undefined.
/// </summary>
public sealed class ConsoleShomer : IShomer
{
    /// <summary>How long to wait for an answer before declining on the operator's behalf.</summary>
    public static readonly TimeSpan DefaultPatience = TimeSpan.FromSeconds(30);

    private static readonly string[] Answers = ["allow once", "allow for the rest of this session", "deny"];

    private readonly IAgentConsole _console;
    private readonly TimeSpan _patience;

    public ConsoleShomer(IAgentConsole console, TimeSpan? patience = null)
    {
        _console = console ?? throw new ArgumentNullException(nameof(console));
        _patience = patience ?? DefaultPatience;
    }

    public Task<ShomerVerdict> AskAsync(
        ShomerRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var answers = Answers.ToArray();
        answers[1] = $"allow '{request.Key}' for the rest of this session";

        var picked = _console.Choose(Title(request), Body(request), answers, _patience);

        return Task.FromResult(picked switch
        {
            0 => ShomerVerdict.Allow,
            1 => ShomerVerdict.AllowAlways,
            _ => ShomerVerdict.Deny,
        });
    }

    private static string Title(ShomerRequest request) =>
        $"{request.ToolName} wants to {Verb(request.Risk)} {request.Target}";

    private static string Verb(ToolRisk risk) => risk switch
    {
        ToolRisk.Executing => "run",
        ToolRisk.Mutating => "change",
        _ => "read",
    };

    private static string Body(ShomerRequest request) =>
        string.IsNullOrWhiteSpace(request.Preview)
            ? "The tool offered no preview of what it will do."
            : request.Preview;
}
