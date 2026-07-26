using System.Text;

namespace Cherub.Vfs;

/// <summary>
/// A likeness of the project (Hebrew <i>demut</i>, likeness — Genesis 1:26). The agent reads and
/// writes through this and sees one coherent tree; the real project underneath is never written
/// to until someone accepts the changes.
///
/// It is an overlay rather than a copy, for the same reason a virtual DOM is not a copy of the
/// document: a copy costs the whole project up front, and goes stale the moment the user edits a
/// file in their own editor — at which point accepting would silently destroy their work. Reading
/// through to the real tree keeps the two in step, and keeping the original of each touched file
/// is what makes both the diff and the conflict check possible.
/// </summary>
public sealed class DemutFileSystem : IVirtualFileSystem
{
    public DemutFileSystem(IVirtualFileSystem project, DemutStage? stage = null)
    {
        Project = project ?? throw new ArgumentNullException(nameof(project));
        Stage = stage ?? new DemutStage();
    }

    /// <summary>The real project beneath the likeness. Only <see cref="Kiyum"/> writes to it.</summary>
    public IVirtualFileSystem Project { get; }

    /// <summary>What the agent has changed but nobody has accepted.</summary>
    public DemutStage Stage { get; }

    public async Task<string> ReadTextAsync(string virtualPath, CancellationToken cancellationToken = default)
    {
        var path = Canonical(virtualPath);
        if (Stage.Find(path) is { } staged)
        {
            return staged.Staged ?? throw new VfsException($"'{virtualPath}' is not a file.");
        }

        return await Project.ReadTextAsync(virtualPath, cancellationToken);
    }

    public async Task WriteTextAsync(
        string virtualPath,
        string content,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);

        var path = Canonical(virtualPath);
        var (original, existed) = await SnapshotAsync(path, cancellationToken);
        Stage.Put(path, content, original, existed);
    }

    public async Task DeleteAsync(string virtualPath, CancellationToken cancellationToken = default)
    {
        var path = Canonical(virtualPath);
        var (original, existed) = await SnapshotAsync(path, cancellationToken);
        Stage.Put(path, null, original, existed);
    }

    public async Task<bool> ExistsAsync(string virtualPath, CancellationToken cancellationToken = default)
    {
        var path = Canonical(virtualPath);
        return Stage.Find(path) is { } staged
            ? staged.Staged is not null
            : await Project.ExistsAsync(virtualPath, cancellationToken);
    }

    public async Task<IReadOnlyList<VfsEntry>> ListAsync(
        string virtualPath,
        CancellationToken cancellationToken = default)
    {
        // The root enumerates mounts, and no staged file can invent one.
        if (string.IsNullOrWhiteSpace(virtualPath) || virtualPath.Trim() == "/")
        {
            return await Project.ListAsync(virtualPath, cancellationToken);
        }

        var directory = Canonical(virtualPath);
        var pending = Pending(directory);

        IReadOnlyList<VfsEntry> real;
        try
        {
            real = await Project.ListAsync(virtualPath, cancellationToken);
        }
        catch (VfsException) when (pending.Count > 0)
        {
            // The directory only exists in the working copy, because the agent created a file
            // inside it. From up here it is a directory like any other.
            real = [];
        }

        return Merge(real, pending, directory);
    }

    /// <summary>Staged paths that sit somewhere below <paramref name="directory"/>.</summary>
    private List<DemutEntry> Pending(string directory)
    {
        var prefix = directory + VirtualPath.Separator;
        var found = new List<DemutEntry>();

        foreach (var entry in Stage.Entries)
        {
            if (entry.Path.StartsWith(prefix, StringComparison.Ordinal))
            {
                found.Add(entry);
            }
        }

        return found;
    }

    private static List<VfsEntry> Merge(
        IReadOnlyList<VfsEntry> real,
        List<DemutEntry> pending,
        string directory)
    {
        var deleted = new HashSet<string>(StringComparer.Ordinal);
        var replaced = new Dictionary<string, DemutEntry>(StringComparer.Ordinal);
        var directories = new HashSet<string>(StringComparer.Ordinal);
        var prefix = directory + VirtualPath.Separator;

        foreach (var entry in pending)
        {
            var rest = entry.Path[prefix.Length..];
            var slash = rest.IndexOf(VirtualPath.Separator);

            if (slash >= 0)
            {
                // Only the directory that contains it is visible from here.
                directories.Add(prefix + rest[..slash]);
                continue;
            }

            if (entry.Staged is null)
            {
                deleted.Add(entry.Path);
            }
            else
            {
                replaced[entry.Path] = entry;
            }
        }

        var merged = new List<VfsEntry>(real.Count + replaced.Count + directories.Count);

        foreach (var entry in real)
        {
            var path = entry.Path.Canonical;
            if (deleted.Contains(path))
            {
                continue;
            }

            directories.Remove(path);
            merged.Add(replaced.Remove(path, out var staged)
                ? new VfsEntry(entry.Path, false, Size(staged))
                : entry);
        }

        foreach (var staged in replaced.Values)
        {
            merged.Add(new VfsEntry(VirtualPath.Parse(staged.Path), false, Size(staged)));
        }

        foreach (var path in directories)
        {
            merged.Add(new VfsEntry(VirtualPath.Parse(path), true, 0));
        }

        merged.Sort((x, y) => string.CompareOrdinal(x.Path.Canonical, y.Path.Canonical));
        return merged;
    }

    /// <summary>
    /// The real file as it stands, read past the stage. This has to bypass the overlay: the second
    /// write to a file must be diffed against what was there before the first, not against the
    /// agent's own previous draft.
    /// </summary>
    private async Task<(string? Original, bool Existed)> SnapshotAsync(
        string path,
        CancellationToken cancellationToken)
    {
        if (!await Project.ExistsAsync(path, cancellationToken))
        {
            return (null, false);
        }

        try
        {
            return (await Project.ReadTextAsync(path, cancellationToken), true);
        }
        catch (VfsException)
        {
            // Over the read cap, or otherwise unreadable. Recorded as existing but uncaptured,
            // which makes the change reviewable and — deliberately — unacceptable: we cannot show
            // what it would overwrite, so we will not overwrite it.
            return (null, true);
        }
    }

    private static long Size(DemutEntry entry) =>
        entry.Staged is null ? 0 : Encoding.UTF8.GetByteCount(entry.Staged);

    private static string Canonical(string virtualPath) => VirtualPath.Parse(virtualPath).Canonical;
}
