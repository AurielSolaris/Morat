namespace Cherub.Vfs;

/// <summary>Caps that keep a single VFS call bounded, mirroring the http tool's response cap.</summary>
public sealed record VfsOptions
{
    /// <summary>Largest file the agent may read in one call. Default 1 MiB.</summary>
    public int MaxReadBytes { get; init; } = 1024 * 1024;

    /// <summary>Largest write the agent may make in one call. Default 1 MiB.</summary>
    public int MaxWriteBytes { get; init; } = 1024 * 1024;

    /// <summary>Cap on entries returned by a single listing. Default 1000.</summary>
    public int MaxListEntries { get; init; } = 1000;

    public static readonly VfsOptions Default = new();
}
