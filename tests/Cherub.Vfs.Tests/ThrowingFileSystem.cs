using Cherub.Vfs;

namespace Cherub.Vfs.Tests;

/// <summary>A filesystem where every mutation fails, for the "record nothing on failure" case.</summary>
internal sealed class ThrowingFileSystem : IVirtualFileSystem
{
    public Task<string> ReadTextAsync(string virtualPath, CancellationToken cancellationToken = default) =>
        throw new VfsException($"'{virtualPath}' is not a file.");

    public Task WriteTextAsync(string virtualPath, string content, CancellationToken cancellationToken = default) =>
        throw new VfsException($"'{virtualPath}' could not be written.");

    public Task DeleteAsync(string virtualPath, CancellationToken cancellationToken = default) =>
        throw new VfsException($"'{virtualPath}' could not be deleted.");

    public Task<IReadOnlyList<VfsEntry>> ListAsync(string virtualPath, CancellationToken cancellationToken = default) =>
        throw new VfsException($"'{virtualPath}' is not a directory.");

    public Task<bool> ExistsAsync(string virtualPath, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);
}
