namespace Cherub.Config;

/// <summary>The http_fetch tool's limits, as expressed in config.cfg.</summary>
public sealed record HttpToolConfig
{
    public int? MaxResponseBytes { get; init; }

    public int? TimeoutSeconds { get; init; }

    public bool? AllowPrivateNetwork { get; init; }

    public IReadOnlyList<string> AllowedHosts { get; init; } = [];
}
