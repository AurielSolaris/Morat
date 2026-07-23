namespace Cherub.Tools.Http;

/// <summary>Limits applied to every fetch. Defaults are deliberately conservative.</summary>
public sealed record HttpFetchOptions
{
    /// <summary>Body bytes read before the response is truncated. Default 2 MiB.</summary>
    public int MaxResponseBytes { get; init; } = 2 * 1024 * 1024;

    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>Redirects are followed manually so every hop is re-validated.</summary>
    public int MaxRedirects { get; init; } = 5;

    public string UserAgent { get; init; } = "Cherub/0.1";

    /// <summary>
    /// When false (the default), hosts resolving to loopback, link-local, or RFC1918
    /// addresses are rejected. Turn on only for trusted local development.
    /// </summary>
    public bool AllowPrivateNetwork { get; init; }

    public IReadOnlyList<string> AllowedSchemes { get; init; } = ["http", "https"];

    /// <summary>Optional allow-list of hostnames. Empty means any host that passes the other checks.</summary>
    public IReadOnlyList<string> AllowedHosts { get; init; } = [];
}
