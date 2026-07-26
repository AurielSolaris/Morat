namespace Cherub.Tui;

/// <summary>
/// The shell's view of the working copy: what the agent has changed there, and whether it becomes
/// real. Kept behind a seam so the shell never learns what a filesystem is — mirroring
/// <see cref="IConversationStore"/> and <see cref="IChangeLedger"/>.
/// </summary>
public interface IWorkspaceDraft
{
    /// <summary>Changes waiting to be accepted, ordered by path.</summary>
    IReadOnlyList<DraftChange> Pending();

    /// <summary>The diff for one path, or for everything pending when null.</summary>
    string Diff(string? path);

    /// <summary>Pushes pending changes to the real project — one path's worth, or all of them.</summary>
    Task<DraftOutcome> AcceptAsync(string? path, CancellationToken cancellationToken = default);

    /// <summary>Discards pending changes without touching the project. Returns how many.</summary>
    int Reject(string? path);
}
