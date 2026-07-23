using Cherub.Config;

namespace Cherub.Config.Tests;

/// <summary>A throwaway directory so file-level tests never touch the real working tree.</summary>
internal sealed class TempWorkspace : IDisposable
{
    public TempWorkspace()
    {
        Paths = new ConfigPaths(
            Directory.CreateTempSubdirectory("cherub-test-").FullName);
    }

    public ConfigPaths Paths { get; }

    public void WriteConfig(string text) => File.WriteAllText(Paths.UserConfig, text);

    public void WriteEnv(string text)
    {
        Directory.CreateDirectory(Paths.StateDirectory);
        File.WriteAllText(Paths.EnvConfig, text);
    }

    public string ReadEnv() => File.ReadAllText(Paths.EnvConfig);

    public void Dispose()
    {
        try
        {
            Directory.Delete(Paths.Root, recursive: true);
        }
        catch (IOException)
        {
            // A locked file on a test agent must not fail the run.
        }
    }
}
