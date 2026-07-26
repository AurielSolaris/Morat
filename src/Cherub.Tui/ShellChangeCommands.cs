namespace Cherub.Tui;

/// <summary>The change-journal commands — /changes and /undo. Split from the loop to keep files one job.</summary>
internal static class ShellChangeCommands
{
    public static void List(IAgentConsole console, IChangeLedger? ledger)
    {
        if (ledger is null)
        {
            console.Notice("the change journal isn't enabled.");
            return;
        }

        var changes = ledger.List();
        if (changes.Count == 0)
        {
            console.Notice("nothing has been changed this session.");
            return;
        }

        foreach (var change in changes)
        {
            console.Notice($"  {change.Number,3}  {change.At.LocalDateTime:HH:mm:ss}  {change.Description}");
        }

        console.Notice("Undo the last one with `/undo`, or a specific one with `/undo <number>`.");
    }

    public static async Task UndoAsync(
        IAgentConsole console,
        IChangeLedger? ledger,
        string? argument,
        CancellationToken cancellationToken)
    {
        if (ledger is null)
        {
            console.Notice("the change journal isn't enabled.");
            return;
        }

        int? number = null;
        if (!string.IsNullOrWhiteSpace(argument))
        {
            if (!int.TryParse(argument.Trim(), out var parsed))
            {
                console.Error($"'{argument.Trim()}' is not a change number. Run /changes to see them.");
                return;
            }

            number = parsed;
        }

        try
        {
            var undone = await ledger.UndoAsync(number, cancellationToken);
            if (undone is null)
            {
                console.Notice(number is null
                    ? "nothing to undo."
                    : $"no change numbered {number} — run /changes to see what is still undoable.");
                return;
            }

            console.Notice($"undid {undone.Number}: {undone.Description}");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // A failed undo leaves the file as the agent left it, which is worth saying plainly:
            // the operator is about to assume the change is gone.
            console.Error($"couldn't undo: {ex.Message} (the change is still in place)");
        }
    }
}
