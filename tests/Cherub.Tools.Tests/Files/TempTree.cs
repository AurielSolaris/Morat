using Cherub.Vfs;

namespace Cherub.Tools.Tests.Files;

/// <summary>
/// A throwaway directory mounted at <c>/work</c>. The search tools walk real listings, so they
/// are exercised against a real tree rather than a fake that would have to reimplement one.
/// </summary>
internal sealed class TempTree : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("cherub-tools-").FullName;

    public IVirtualFileSystem Files =>
        new HostVirtualFileSystem(new VfsMountTable(VfsMount.ForCurrentOs("work", _root)));

    public Meraglim Scouts(MeraglimOptions? options = null) => new(Files, options);

    public void Write(string relative, string content)
    {
        var full = Path.Combine(_root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, content);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
            // A locked file on a test agent must not fail the run.
        }
    }
}
