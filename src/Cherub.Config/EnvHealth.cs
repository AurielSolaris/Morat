namespace Cherub.Config;

/// <summary>Why env.cfg needs regenerating, if it does.</summary>
public enum EnvHealth
{
    Healthy,

    Missing,

    /// <summary>Present but unparseable — hand-edited or truncated.</summary>
    Corrupt,

    /// <summary>Parses, but was generated from a different config.cfg than the one on disk.</summary>
    Stale,
}
