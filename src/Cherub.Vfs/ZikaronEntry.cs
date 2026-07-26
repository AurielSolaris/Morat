namespace Cherub.Vfs;

/// <summary>
/// One remembered change. <paramref name="Existed"/> is what separates "the agent created this
/// file" from "the agent overwrote it", and the two undo to different things — deleting a file
/// that was already there would be a worse accident than the one undo exists to fix.
/// </summary>
/// <param name="Before">
/// The content displaced by the change, or null when there was none. Null with
/// <paramref name="Existed"/> true means the file could not be snapshotted, so it cannot be undone.
/// </param>
public sealed record ZikaronEntry(
    int Number,
    string Path,
    string? Before,
    bool Existed,
    DateTimeOffset At)
{
    /// <summary>False when undoing this entry would guess at content it never captured.</summary>
    public bool CanRevert => !Existed || Before is not null;

    /// <summary>A one-line description for a listing.</summary>
    public string Summary => !Existed
        ? $"created {Path}"
        : Before is null ? $"changed {Path} (not recoverable)" : $"overwrote {Path}";
}
