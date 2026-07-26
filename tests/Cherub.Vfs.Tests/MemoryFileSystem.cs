using Cherub.Vfs;

namespace Cherub.Vfs.Tests;

/// <summary>An in-memory <see cref="IVirtualFileSystem"/> for testing decorators without disk.</summary>
internal sealed class MemoryFileSystem : IVirtualFileSystem
{
    private readonly Dictionary<string, string> _files = new(StringComparer.Ordinal);

    /// <summary>Paths whose reads fail, modelling a file too large or too locked to snapshot.</summary>
    public HashSet<string> Unreadable { get; } = new(StringComparer.Ordinal);

    public List<string> Deleted { get; } = [];

    public void Seed(string virtualPath, string content) => _files[virtualPath] = content;

    public string? Content(string virtualPath) => _files.GetValueOrDefault(virtualPath);

    public Task<string> ReadTextAsync(string virtualPath, CancellationToken cancellationToken = default)
    {
        if (Unreadable.Contains(virtualPath))
        {
            throw new VfsException($"'{virtualPath}' is too large to read.");
        }

        return _files.TryGetValue(virtualPath, out var content)
            ? Task.FromResult(content)
            : throw new VfsException($"'{virtualPath}' is not a file.");
    }

    public Task WriteTextAsync(string virtualPath, string content, CancellationToken cancellationToken = default)
    {
        _files[virtualPath] = content;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(string virtualPath, CancellationToken cancellationToken = default)
    {
        Deleted.Add(virtualPath);
        _files.Remove(virtualPath);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<VfsEntry>> ListAsync(string virtualPath, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<VfsEntry>>([]);

    public Task<bool> ExistsAsync(string virtualPath, CancellationToken cancellationToken = default) =>
        Task.FromResult(_files.ContainsKey(virtualPath));
}
