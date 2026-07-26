namespace Cherub.Vfs;

/// <summary>How one line appears in a diff.</summary>
public enum DiffMark
{
    /// <summary>Unchanged, shown for context.</summary>
    Context,

    /// <summary>Present before, gone after.</summary>
    Removed,

    /// <summary>Absent before, present after.</summary>
    Added,
}
