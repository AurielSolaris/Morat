namespace Cherub.Tui;

/// <summary>The saved-conversation commands — /list and /resume. Split from the loop to keep files one job.</summary>
internal static class ShellConversationCommands
{
    public static void List(IAgentConsole console, IConversationStore? store, string? currentId)
    {
        if (store is null)
        {
            console.Notice("conversation history isn't enabled.");
            return;
        }

        var summaries = store.List();
        if (summaries.Count == 0)
        {
            console.Notice("no saved conversations yet.");
            return;
        }

        foreach (var summary in summaries)
        {
            var here = summary.Id == currentId ? " (current)" : string.Empty;
            console.Notice(
                $"{summary.Id}{here}  {summary.Updated.LocalDateTime:yyyy-MM-dd HH:mm}  "
                + $"[{summary.MessageCount} msg] {summary.Title}");
        }

        console.Notice("Resume one with `/resume <id>` (a unique prefix works too).");
    }

    /// <summary>The conversation to switch to, or null when the shell should stay where it is.</summary>
    public static ResumedConversation? Resume(IAgentConsole console, IConversationStore? store, string? argument)
    {
        if (store is null)
        {
            console.Notice("conversation history isn't enabled.");
            return null;
        }

        if (string.IsNullOrWhiteSpace(argument))
        {
            console.Error("usage: /resume <id>. Run /list to see saved conversations.");
            return null;
        }

        var resumed = store.Resume(argument.Trim());
        if (resumed is null)
        {
            console.Error($"no conversation matches '{argument.Trim()}'. Run /list to see the ids.");
        }

        return resumed;
    }
}
