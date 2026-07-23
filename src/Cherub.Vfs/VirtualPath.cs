namespace Cherub.Vfs;

/// <summary>
/// An agent-facing path: always '/'-rooted, '/'-separated, and free of any host prefix. The
/// first segment names the mount; the rest is the path within it. Parsing normalises '.' and
/// '..' and refuses anything that would climb above the mount root, so a traversal attempt is
/// rejected before it can ever reach a real path.
/// </summary>
public readonly struct VirtualPath
{
    public const char Separator = '/';

    private VirtualPath(string mountName, IReadOnlyList<string> segments, string canonical)
    {
        MountName = mountName;
        Segments = segments;
        Canonical = canonical;
    }

    /// <summary>The mount this path lives in (its first segment).</summary>
    public string MountName { get; }

    /// <summary>The path segments within the mount, '.' and '..' already resolved.</summary>
    public IReadOnlyList<string> Segments { get; }

    /// <summary>The normalised <c>/mount/a/b</c> form. Safe to show the model.</summary>
    public string Canonical { get; }

    public override string ToString() => Canonical;

    public static VirtualPath Parse(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new VfsException("A virtual path is required.");
        }

        if (path.IndexOf('\\') >= 0)
        {
            // '\' is a separator on NTFS; forbidding it keeps one path meaning the same thing on
            // every host and stops a Windows separator being smuggled past segment parsing.
            throw new VfsException($"'{path}' contains a '\\'; virtual paths use '/' only.");
        }

        if (path[0] != Separator)
        {
            throw new VfsException($"'{path}' must start with '/'.");
        }

        var stack = new List<string>();
        foreach (var part in path.Split(Separator, StringSplitOptions.RemoveEmptyEntries))
        {
            if (part == ".")
            {
                continue;
            }

            if (part == "..")
            {
                // stack[0] is the mount name; a pop needs a real segment above it. Fewer than two
                // entries means '..' would climb to or above the mount root.
                if (stack.Count <= 1)
                {
                    throw new VfsException($"'{path}' escapes its mount.");
                }

                stack.RemoveAt(stack.Count - 1);
                continue;
            }

            if (part.Any(char.IsControl))
            {
                throw new VfsException($"'{path}' contains a control character.");
            }

            stack.Add(part);
        }

        if (stack.Count == 0)
        {
            throw new VfsException($"'{path}' names no mount.");
        }

        var canonical = Separator + string.Join(Separator, stack);
        return new VirtualPath(stack[0], stack.GetRange(1, stack.Count - 1), canonical);
    }
}
