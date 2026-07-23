using Cherub.Core.Abstractions;
using Cherub.Core.Agents;
using Cherub.Core.Conversation;

namespace Cherub.Tui;

/// <summary>The read-eval-print loop over an <see cref="Agent"/>.</summary>
public sealed class AgentShell
{
    private readonly Agent _agent;
    private readonly IAgentConsole _console;
    private readonly string _provider;
    private readonly IModelStore? _modelStore;
    private readonly IConversationStore? _conversations;
    private readonly List<AgentMessage> _transcript = [];

    private TokenUsage _sessionUsage = TokenUsage.Zero;
    private int _turns;
    private string? _conversationId;

    public AgentShell(
        Agent agent,
        IAgentConsole console,
        string provider,
        IModelStore? modelStore = null,
        IConversationStore? conversations = null)
    {
        _agent = agent ?? throw new ArgumentNullException(nameof(agent));
        _console = console ?? throw new ArgumentNullException(nameof(console));
        _provider = provider;
        _modelStore = modelStore;
        _conversations = conversations;
    }

    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        _console.Banner(_provider, _agent.Options.Model);

        while (!cancellationToken.IsCancellationRequested)
        {
            var input = _console.ReadPrompt();

            if (input is null || input.Equals("/exit", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(input))
            {
                continue;
            }

            if (input.StartsWith('/'))
            {
                await HandleCommandAsync(input, cancellationToken);
                continue;
            }

            await TurnAsync(input, cancellationToken);
        }
    }

    private async Task HandleCommandAsync(string input, CancellationToken cancellationToken)
    {
        var parts = input.Split(' ', 2, StringSplitOptions.TrimEntries);
        var command = parts[0].ToLowerInvariant();
        var argument = parts.Length > 1 ? parts[1] : null;

        switch (command)
        {
            case "/reset":
                _transcript.Clear();
                _conversationId = null;  // next turn starts a fresh, separately-saved conversation
                _console.Notice("transcript cleared");
                break;
            case "/model":
                ShellInfoCommands.Model(_console, _agent, _provider, _modelStore, argument);
                break;
            case "/models":
                await ModelListing.ShowAsync(_console, _agent, _provider, argument, cancellationToken);
                break;
            case "/list":
                ListConversations();
                break;
            case "/resume":
                ResumeConversation(argument);
                break;
            case "/usage":
                ShellInfoCommands.Usage(_console, _turns, _sessionUsage);
                break;
            case "/help":
                ShellInfoCommands.Help(_console);
                break;
            default:
                _console.Error($"unknown command '{command}'. Type /help for the list.");
                break;
        }
    }

    private void ListConversations()
    {
        if (_conversations is null)
        {
            _console.Notice("conversation history isn't enabled.");
            return;
        }

        var summaries = _conversations.List();
        if (summaries.Count == 0)
        {
            _console.Notice("no saved conversations yet.");
            return;
        }

        foreach (var summary in summaries)
        {
            var here = summary.Id == _conversationId ? " (current)" : string.Empty;
            _console.Notice(
                $"{summary.Id}{here}  {summary.Updated.LocalDateTime:yyyy-MM-dd HH:mm}  "
                + $"[{summary.MessageCount} msg] {summary.Title}");
        }

        _console.Notice("Resume one with `/resume <id>` (a unique prefix works too).");
    }

    private void ResumeConversation(string? argument)
    {
        if (_conversations is null)
        {
            _console.Notice("conversation history isn't enabled.");
            return;
        }

        if (string.IsNullOrWhiteSpace(argument))
        {
            _console.Error("usage: /resume <id>. Run /list to see saved conversations.");
            return;
        }

        var resumed = _conversations.Resume(argument.Trim());
        if (resumed is null)
        {
            _console.Error($"no conversation matches '{argument.Trim()}'. Run /list to see the ids.");
            return;
        }

        _transcript.Clear();
        _transcript.AddRange(resumed.Messages);
        _conversationId = resumed.Id;
        _console.Notice($"resumed {resumed.Id} ({resumed.Messages.Count} messages). Keep typing to continue it.");
    }

    private async Task TurnAsync(string input, CancellationToken cancellationToken)
    {
        _conversationId ??= _conversations?.StartNew();
        _transcript.Add(AgentMessage.FromUser(input));
        var startedAt = _transcript.Count;

        try
        {
            var result = await _console.WhileWorkingAsync(
                "thinking",
                () => _agent.ContinueAsync(_transcript, cancellationToken));

            _transcript.Clear();
            _transcript.AddRange(result.Transcript);
            _sessionUsage = _sessionUsage.Add(result.Usage);
            _turns++;
            Persist();

            _console.ToolActivity(SummariseTools(result.Transcript, startedAt));

            if (string.IsNullOrWhiteSpace(result.Text))
            {
                // A blank panel looks like a bug. Say what happened: the model ended its turn
                // with neither text nor a tool call — common with some providers/models.
                _console.Notice("the model returned an empty response. Try rephrasing, or /model to switch.");
            }
            else
            {
                _console.Assistant(result.Text);
            }

            if (result.StopReason == AgentStopReason.IterationLimit)
            {
                _console.Notice($"stopped at the {result.Iterations} iteration limit");
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _console.Error($"request failed: {ex.Message}");
        }
    }

    private void Persist()
    {
        if (_conversations is null || _conversationId is null)
        {
            return;
        }

        try
        {
            _conversations.Save(_conversationId, _transcript, _provider, _agent.Options.Model);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // History is a convenience; a failed save must never sink the turn the user just had.
            _console.Error($"couldn't save the conversation: {ex.Message}");
        }
    }

    /// <summary>Pairs each tool call from this turn with the outcome that answered it.</summary>
    internal static List<ToolActivityEntry> SummariseTools(IReadOnlyList<AgentMessage> transcript, int from)
    {
        var names = new Dictionary<string, string>();
        var entries = new List<ToolActivityEntry>();

        for (var i = Math.Max(0, from); i < transcript.Count; i++)
        {
            foreach (var call in transcript[i].ToolCalls)
            {
                names[call.Id] = call.Name;
            }

            foreach (var outcome in transcript[i].ToolResults)
            {
                entries.Add(new ToolActivityEntry(
                    names.GetValueOrDefault(outcome.ToolUseId, outcome.ToolUseId),
                    outcome.IsError,
                    Summarise(outcome.Content)));
            }
        }

        return entries;
    }

    private static string Summarise(string content)
    {
        var firstLine = content.AsSpan();
        var breakAt = firstLine.IndexOfAny('\r', '\n');
        if (breakAt >= 0)
        {
            firstLine = firstLine[..breakAt];
        }

        return firstLine.Length <= 80 ? firstLine.ToString() : string.Concat(firstLine[..79], "…");
    }
}
