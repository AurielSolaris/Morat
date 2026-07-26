namespace Cherub.Vfs;

/// <summary>Bounds on a search, so one call cannot walk an entire disk into the transcript.</summary>
public sealed record MeraglimOptions
{
    /// <summary>Files examined before the walk gives up. Default 20,000.</summary>
    public int MaxFilesScanned { get; init; } = 20_000;

    /// <summary>Results returned before the search reports itself truncated. Default 200.</summary>
    public int MaxResults { get; init; } = 200;

    /// <summary>Directory levels descended below the search root. Default 24.</summary>
    public int MaxDepth { get; init; } = 24;

    /// <summary>
    /// Directory names never descended into. These are where a search goes to die: thousands of
    /// files that are build output or someone else's source, and none of them what was asked for.
    /// Replace the set to search them anyway.
    /// </summary>
    public IReadOnlySet<string> SkipDirectories { get; init; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        ".git", ".hg", ".svn", "node_modules", "bin", "obj", "target", "dist", "build",
        ".venv", "venv", "__pycache__", ".idea", ".vs", "packages", "artifacts",
    };

    public static readonly MeraglimOptions Default = new();
}
