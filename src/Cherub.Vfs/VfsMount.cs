using System.Runtime.InteropServices;

namespace Cherub.Vfs;

/// <summary>
/// Binds a virtual mount name to a real host directory. The host root lives here and nowhere the
/// model can see it: everything the agent receives is expressed against <see cref="Name"/>. The
/// mount owns the translation both ways and the containment check that keeps a resolved path
/// inside its root.
/// </summary>
public sealed class VfsMount
{
    private readonly string _root;

    public VfsMount(string name, string hostRoot, FileSystemKind kind)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Contains(VirtualPath.Separator) || name.Contains('\\'))
        {
            throw new VfsException($"Mount name '{name}' must be a single path segment.");
        }

        Name = name;
        Kind = kind;
        // Canonicalise once so every containment comparison is against a stable, absolute root.
        _root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(hostRoot));
    }

    public string Name { get; }

    public FileSystemKind Kind { get; }

    public bool CaseSensitive => Kind == FileSystemKind.Ext4;

    private StringComparison Comparison =>
        CaseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;

    /// <summary>A mount whose case behaviour matches the host OS (NTFS on Windows, else ext4).</summary>
    public static VfsMount ForCurrentOs(string name, string hostRoot) =>
        new(name, hostRoot, RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
            ? FileSystemKind.Ntfs
            : FileSystemKind.Ext4);

    /// <summary>Maps a virtual path to its real host path, refusing anything outside the root.</summary>
    public string ToHostPath(VirtualPath path)
    {
        if (!string.Equals(path.MountName, Name, Comparison))
        {
            throw new VfsException($"'{path}' is not on mount '{Name}'.");
        }

        var combined = Path.GetFullPath(Path.Combine([_root, .. path.Segments]));

        // Backstop behind VirtualPath's own '..' handling: even after full canonicalisation the
        // result must still sit under the root. Catches separator and rooted-segment quirks (a
        // segment like "C:") that slip past segment parsing.
        if (!IsInsideRoot(combined))
        {
            throw new VfsException($"'{path}' escapes its mount.");
        }

        return combined;
    }

    /// <summary>Re-expresses a real host path under this root as a virtual path. Never leaks the root.</summary>
    public VirtualPath ToVirtual(string hostFullPath)
    {
        var full = Path.GetFullPath(hostFullPath);
        if (!IsInsideRoot(full))
        {
            throw new VfsException($"A path outside mount '{Name}' cannot be shown.");
        }

        var relative = full.Length <= _root.Length
            ? string.Empty
            : full[(_root.Length + 1)..].Replace(Path.DirectorySeparatorChar, VirtualPath.Separator);

        return VirtualPath.Parse(relative.Length == 0
            ? $"{VirtualPath.Separator}{Name}"
            : $"{VirtualPath.Separator}{Name}{VirtualPath.Separator}{relative}");
    }

    private bool IsInsideRoot(string fullPath) =>
        string.Equals(fullPath, _root, Comparison)
        || fullPath.StartsWith(_root + Path.DirectorySeparatorChar, Comparison);
}
