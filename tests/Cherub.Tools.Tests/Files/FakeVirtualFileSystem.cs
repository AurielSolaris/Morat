using Cherub.Vfs;

namespace Cherub.Tools.Tests.Files;

/// <summary>An in-memory <see cref="IVirtualFileSystem"/> so tool tests never touch disk.</summary>
internal sealed class FakeVirtualFileSystem : IVirtualFileSystem
{
    private readonly Dictionary<string, string> _files = new(StringComparer.Ordinal);

    public Func<string, Exception>? OnRead { get; init; }

    public List<(string Path, string Content)> Writes { get; } = [];

    public IReadOnlyList<VfsEntry> Listing { get; init; } = [];

    public void Seed(string virtualPath, string content) => _files[virtualPath] = content;

    public Task<string> ReadTextAsync(string virtualPath, CancellationToken cancellationToken = default)
    {
        if (OnRead is not null)
        {
            throw OnRead(virtualPath);
        }

        return _files.TryGetValue(virtualPath, out var content)
            ? Task.FromResult(content)
            : throw new VfsException($"'{virtualPath}' is not a file.");
    }

    public Task WriteTextAsync(string virtualPath, string content, CancellationToken cancellationToken = default)
    {
        Writes.Add((virtualPath, content));
        _files[virtualPath] = content;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(string virtualPath, CancellationToken cancellationToken = default)
    {
        _files.Remove(virtualPath);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<VfsEntry>> ListAsync(string virtualPath, CancellationToken cancellationToken = default) =>
        Task.FromResult(Listing);

    public Task<bool> ExistsAsync(string virtualPath, CancellationToken cancellationToken = default) =>
        Task.FromResult(_files.ContainsKey(virtualPath));
}
