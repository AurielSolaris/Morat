namespace Cherub.Vfs;

/// <summary>
/// The file capability the agent sees. Every member speaks virtual paths (strings in
/// <c>/mount/...</c> form); no host path crosses this seam in either direction. Implementations
/// throw <see cref="VfsException"/> for anything the agent did wrong, with a message that names
/// only the virtual path.
/// </summary>
public interface IVirtualFileSystem
{
    Task<string> ReadTextAsync(string virtualPath, CancellationToken cancellationToken = default);

    Task WriteTextAsync(string virtualPath, string content, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes a file. Host-side only: no tool exposes this to the model, and it exists so undo
    /// can take back a file the agent created. Directories are refused — a recursive delete
    /// driven by a virtual path is not a capability this layer is willing to have.
    /// </summary>
    Task DeleteAsync(string virtualPath, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<VfsEntry>> ListAsync(string virtualPath, CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(string virtualPath, CancellationToken cancellationToken = default);
}
