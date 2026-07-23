namespace Cherub.Config;

/// <summary>Where the two config files live, relative to a root directory.</summary>
public sealed class ConfigPaths
{
    public const string UserConfigFileName = "config.cfg";
    public const string StateDirectoryName = ".cherub";
    public const string EnvConfigFileName = "env.cfg";
    public const string ConversationsDirectoryName = "conversations";

    public ConfigPaths(string root)
    {
        Root = Path.GetFullPath(root);
    }

    public string Root { get; }

    /// <summary>Hand-edited by the user.</summary>
    public string UserConfig => Path.Combine(Root, UserConfigFileName);

    public string StateDirectory => Path.Combine(Root, StateDirectoryName);

    /// <summary>Generated from <see cref="UserConfig"/>; safe to delete and rebuild.</summary>
    public string EnvConfig => Path.Combine(StateDirectory, EnvConfigFileName);

    /// <summary>
    /// Per-project conversation history. Kept under the project's own <c>.cherub</c> rather than a
    /// global home directory: the coding session belongs to the project and is nothing to hide.
    /// </summary>
    public string ConversationsDirectory => Path.Combine(StateDirectory, ConversationsDirectoryName);

    public static ConfigPaths ForCurrentDirectory() => new(Directory.GetCurrentDirectory());
}
