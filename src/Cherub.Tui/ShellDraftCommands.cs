namespace Cherub.Tui;

/// <summary>The working-copy commands — /diff, /accept and /reject. Split from the loop to keep files one job.</summary>
internal static class ShellDraftCommands
{
    /// <summary>
    /// The nudge printed after a turn that left changes staged. Without it the agent says it
    /// edited a file, nothing appears on disk, and the review step looks like a bug.
    /// </summary>
    public static void Announce(IAgentConsole console, IWorkspaceDraft? draft)
    {
        var pending = draft?.Pending();
        if (pending is null || pending.Count == 0)
        {
            return;
        }

        var files = pending.Count == 1 ? "file" : "files";
        var added = pending.Sum(c => c.Added);
        var removed = pending.Sum(c => c.Removed);

        console.Notice(
            $"{pending.Count} {files} changed in the working copy (+{added} -{removed}) — "
            + "/diff to review, /accept to apply, /reject to discard.");
    }

    public static void Diff(IAgentConsole console, IWorkspaceDraft? draft, string? path)
    {
        if (!Ready(console, draft, out var live))
        {
            return;
        }

        if (live.Pending().Count == 0)
        {
            console.Notice("nothing staged — the working copy matches the project.");
            return;
        }

        var diff = live.Diff(Normalise(path));
        if (string.IsNullOrWhiteSpace(diff))
        {
            console.Error($"nothing staged for '{path}'. Run /diff with no argument to see what is.");
            return;
        }

        console.Diff(diff);
    }

    public static async Task AcceptAsync(
        IAgentConsole console,
        IWorkspaceDraft? draft,
        string? path,
        CancellationToken cancellationToken)
    {
        if (!Ready(console, draft, out var live))
        {
            return;
        }

        if (live.Pending().Count == 0)
        {
            console.Notice("nothing staged to accept.");
            return;
        }

        try
        {
            var outcome = await live.AcceptAsync(Normalise(path), cancellationToken);

            if (outcome.Applied.Count == 0 && outcome.Conflicted.Count == 0)
            {
                console.Error($"nothing staged for '{path}'. Run /diff to see what is.");
                return;
            }

            if (outcome.Applied.Count > 0)
            {
                var files = outcome.Applied.Count == 1 ? "file" : "files";
                console.Notice($"applied {outcome.Applied.Count} {files} to the project.");
            }

            foreach (var conflict in outcome.Conflicted)
            {
                // Left staged and untouched on disk. Say why, or this reads as a silent failure.
                console.Error(
                    $"{conflict} changed since the agent read it, so it was left alone. "
                    + $"Run `/diff {conflict}` to see what was proposed, or `/reject {conflict}` to drop it.");
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            console.Error($"couldn't apply the changes: {ex.Message}");
        }
    }

    public static void Reject(IAgentConsole console, IWorkspaceDraft? draft, string? path)
    {
        if (!Ready(console, draft, out var live))
        {
            return;
        }

        var dropped = live.Reject(Normalise(path));
        if (dropped == 0)
        {
            console.Notice(path is null ? "nothing staged to discard." : $"nothing staged for '{path}'.");
            return;
        }

        var files = dropped == 1 ? "change" : "changes";
        console.Notice($"discarded {dropped} {files}. The project was never touched.");
    }

    private static bool Ready(IAgentConsole console, IWorkspaceDraft? draft, out IWorkspaceDraft live)
    {
        if (draft is null)
        {
            console.Notice("the working copy isn't enabled — the agent writes to the project directly.");
            live = null!;
            return false;
        }

        live = draft;
        return true;
    }

    private static string? Normalise(string? path) =>
        string.IsNullOrWhiteSpace(path) ? null : path.Trim();
}
