namespace Cherub.Vfs;

/// <summary>
/// The set of mounts the agent may reach, keyed by mount name. Mount names are matched without
/// regard to case so the agent never has to guess capitalisation; the per-mount
/// <see cref="VfsMount.Kind"/> still governs case <em>inside</em> a mount.
/// </summary>
public sealed class VfsMountTable
{
    private readonly Dictionary<string, VfsMount> _mounts = new(StringComparer.OrdinalIgnoreCase);

    public VfsMountTable(params IEnumerable<VfsMount> mounts)
    {
        foreach (var mount in mounts)
        {
            if (!_mounts.TryAdd(mount.Name, mount))
            {
                throw new VfsException($"Mount '{mount.Name}' is declared twice.");
            }
        }

        if (_mounts.Count == 0)
        {
            throw new VfsException("At least one mount is required.");
        }
    }

    public IReadOnlyCollection<VfsMount> Mounts => _mounts.Values;

    public VfsMount Find(string mountName) =>
        _mounts.TryGetValue(mountName, out var mount)
            ? mount
            : throw new VfsException(
                $"No mount named '{mountName}'. Available: {string.Join(", ", _mounts.Keys)}.");

    public VfsMount FindFor(VirtualPath path) => Find(path.MountName);
}
