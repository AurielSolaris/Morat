namespace Cherub.Vfs.Tests;

/// <summary>A throwaway host directory so VFS tests never touch the real working tree.</summary>
internal sealed class TempDirectory : IDisposable
{
    public TempDirectory() =>
        Path = System.IO.Directory.CreateTempSubdirectory("cherub-vfs-").FullName;

    public string Path { get; }

    public string Write(string relative, string content)
    {
        var full = System.IO.Path.Combine(Path, relative);
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(full)!);
        File.WriteAllText(full, content);
        return full;
    }

    public void Dispose()
    {
        try
        {
            System.IO.Directory.Delete(Path, recursive: true);
        }
        catch (IOException)
        {
            // A locked file on a test agent must not fail the run.
        }
    }
}
