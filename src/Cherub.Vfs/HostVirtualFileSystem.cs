using System.Text;

namespace Cherub.Vfs;

/// <summary>
/// <see cref="IVirtualFileSystem"/> backed by the real host filesystem through a
/// <see cref="VfsMountTable"/>. This is the only place a host path exists: it is built for the IO
/// call and never returned. Reads and writes are capped by <see cref="VfsOptions"/> so one call
/// cannot pull an unbounded file into the transcript.
/// </summary>
public sealed class HostVirtualFileSystem : IVirtualFileSystem
{
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    private readonly VfsMountTable _mounts;
    private readonly VfsOptions _options;

    public HostVirtualFileSystem(VfsMountTable mounts, VfsOptions? options = null)
    {
        _mounts = mounts;
        _options = options ?? VfsOptions.Default;
    }

    public async Task<string> ReadTextAsync(string virtualPath, CancellationToken cancellationToken = default)
    {
        var (_, host) = Resolve(virtualPath);
        if (!File.Exists(host))
        {
            throw new VfsException($"'{virtualPath}' is not a file.");
        }

        try
        {
            var length = new FileInfo(host).Length;
            if (length > _options.MaxReadBytes)
            {
                // A VfsException here is not an IOException, so the filter below lets it through.
                throw new VfsException(
                    $"'{virtualPath}' is {length} bytes; the read cap is {_options.MaxReadBytes}.");
            }

            return await File.ReadAllTextAsync(host, Encoding.UTF8, cancellationToken);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw Translate(virtualPath, ex);
        }
    }

    public async Task WriteTextAsync(
        string virtualPath,
        string content,
        CancellationToken cancellationToken = default)
    {
        var byteCount = Encoding.UTF8.GetByteCount(content);
        if (byteCount > _options.MaxWriteBytes)
        {
            throw new VfsException($"The write is {byteCount} bytes; the cap is {_options.MaxWriteBytes}.");
        }

        var (_, host) = Resolve(virtualPath);

        try
        {
            var parent = Path.GetDirectoryName(host);
            if (parent is not null)
            {
                Directory.CreateDirectory(parent);
            }

            await File.WriteAllTextAsync(host, content, Utf8NoBom, cancellationToken);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw Translate(virtualPath, ex);
        }
    }

    public Task DeleteAsync(string virtualPath, CancellationToken cancellationToken = default)
    {
        var (_, host) = Resolve(virtualPath);

        if (Directory.Exists(host))
        {
            throw new VfsException($"'{virtualPath}' is a directory; only files can be deleted.");
        }

        try
        {
            File.Delete(host);
            return Task.CompletedTask;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw Translate(virtualPath, ex);
        }
    }

    public Task<IReadOnlyList<VfsEntry>> ListAsync(
        string virtualPath,
        CancellationToken cancellationToken = default)
    {
        // Listing the root enumerates the mounts themselves, so the agent can discover what it may
        // reach without being told the names — and still never sees a host root.
        if (string.IsNullOrWhiteSpace(virtualPath) || virtualPath.Trim() == "/")
        {
            IReadOnlyList<VfsEntry> roots = _mounts.Mounts
                .Select(m => new VfsEntry(VirtualPath.Parse($"/{m.Name}"), true, 0))
                .ToList();
            return Task.FromResult(roots);
        }

        var (mount, host) = Resolve(virtualPath);
        if (!Directory.Exists(host))
        {
            throw new VfsException($"'{virtualPath}' is not a directory.");
        }

        try
        {
            var entries = new List<VfsEntry>();
            foreach (var child in Directory.EnumerateFileSystemEntries(host).OrderBy(p => p, StringComparer.Ordinal))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var isDirectory = Directory.Exists(child);
                var size = isDirectory ? 0L : new FileInfo(child).Length;
                entries.Add(new VfsEntry(mount.ToVirtual(child), isDirectory, size));
                if (entries.Count >= _options.MaxListEntries)
                {
                    break;
                }
            }

            return Task.FromResult<IReadOnlyList<VfsEntry>>(entries);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw Translate(virtualPath, ex);
        }
    }

    public Task<bool> ExistsAsync(string virtualPath, CancellationToken cancellationToken = default)
    {
        var (_, host) = Resolve(virtualPath);
        return Task.FromResult(File.Exists(host) || Directory.Exists(host));
    }

    private (VfsMount Mount, string HostPath) Resolve(string virtualPath)
    {
        var path = VirtualPath.Parse(virtualPath);
        var mount = _mounts.FindFor(path);
        return (mount, mount.ToHostPath(path));
    }

    // Turn a host IO failure into a virtual-only reason. The OS message carries the host path, so
    // it is never forwarded — the category is inferred from the exception instead, and the
    // original is kept as the inner exception for server-side logging the model never sees. This
    // keeps failures debuggable without breaking the privacy the whole layer exists to provide.
    private static VfsException Translate(string virtualPath, Exception ex) => ex switch
    {
        UnauthorizedAccessException =>
            new VfsException($"Access to '{virtualPath}' was denied — check the file's permissions.", ex),
        FileNotFoundException or DirectoryNotFoundException =>
            new VfsException($"'{virtualPath}' no longer exists.", ex),
        IOException io when IsInUse(io) =>
            new VfsException($"'{virtualPath}' is in use by another program; close it and try again.", ex),
        _ =>
            new VfsException($"'{virtualPath}' could not be accessed due to an I/O error.", ex),
    };

    // ERROR_SHARING_VIOLATION (32) and ERROR_LOCK_VIOLATION (33): the Win32 code lives in the low
    // 16 bits of the HResult. This is the transient "another process has the file open" case.
    private static bool IsInUse(IOException io) => (io.HResult & 0xFFFF) is 32 or 33;
}
