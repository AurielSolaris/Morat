namespace Cherub.Vfs;

/// <summary>
/// One file's pending state in the working copy: what the agent left there, and what was really
/// there when it first touched it.
/// </summary>
/// <param name="Staged">The agent's version, or null when it staged a deletion.</param>
/// <param name="Original">
/// The real contents when this file was first staged. Kept for two reasons: it is one side of
/// the diff the user reviews, and it is how we notice at accept time that the real file has moved
/// on since — which is the difference between applying a change and destroying someone's work.
/// </param>
/// <param name="Existed">Whether the file was really there when it was first staged.</param>
public sealed record DemutEntry(string Path, string? Staged, string? Original, bool Existed)
{
    public DemutChangeKind Kind => !Existed
        ? DemutChangeKind.Created
        : Staged is null ? DemutChangeKind.Deleted : DemutChangeKind.Modified;

    /// <summary>
    /// False when accepting this would change nothing — a file created and then deleted again, or
    /// one edited back to exactly what it was. Those are not changes and should not be reviewed
    /// as though they were.
    /// </summary>
    public bool HasEffect => Existed
        ? Staged is null || !string.Equals(Staged, Original, StringComparison.Ordinal)
        : Staged is not null;

    /// <summary>A one-line description for a listing.</summary>
    public string Summary => Kind switch
    {
        DemutChangeKind.Created => $"create {Path}",
        DemutChangeKind.Deleted => $"delete {Path}",
        _ => $"modify {Path}",
    };

    /// <summary>
    /// True when the real file still looks the way it did when this change was staged, so
    /// applying it would replace what the agent actually read.
    /// </summary>
    /// <param name="realNow">The real contents now, or null if the file is not there.</param>
    public bool StillMatches(string? realNow) => Existed
        ? realNow is not null && string.Equals(realNow, Original, StringComparison.Ordinal)
        : realNow is null;
}
