namespace Cherub.Tui;

/// <summary>
/// The shell's view of what the agent has changed and how to take it back, kept behind a seam so
/// the shell never learns what a file is — mirroring <see cref="IConversationStore"/>.
/// </summary>
public interface IChangeLedger
{
    /// <summary>Changes made this session, oldest first.</summary>
    IReadOnlyList<ChangeSummary> List();

    /// <summary>
    /// Undoes a change — the most recent when <paramref name="number"/> is null — and returns what
    /// was undone, or null when there was no such change to undo.
    /// </summary>
    Task<ChangeSummary?> UndoAsync(int? number, CancellationToken cancellationToken = default);
}
