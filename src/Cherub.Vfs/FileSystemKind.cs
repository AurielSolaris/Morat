namespace Cherub.Vfs;

/// <summary>
/// The filesystem semantics a mount emulates. This is the compatibility knob: virtual paths
/// look identical to the agent whichever host it runs on, but name resolution honours the
/// target's rules — NTFS folds case, ext4 does not.
/// </summary>
public enum FileSystemKind
{
    /// <summary>Case-insensitive name matching (Windows/NTFS behaviour).</summary>
    Ntfs,

    /// <summary>Case-sensitive name matching (Linux/ext4 behaviour).</summary>
    Ext4,
}
