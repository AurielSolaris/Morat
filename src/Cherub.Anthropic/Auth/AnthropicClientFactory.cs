using Anthropic;

namespace Cherub.Anthropic.Auth;

/// <summary>Builds an <see cref="AnthropicClient"/> under the configured auth policy.</summary>
public static class AnthropicClientFactory
{
    /// <summary>
    /// In <see cref="AnthropicAuthMode.Explicit"/> mode (the default) a client is only built
    /// from a key or token supplied here; with neither, this throws rather than construct a
    /// keyless client that the SDK would silently back with an ambient credential. In
    /// <see cref="AnthropicAuthMode.Cli"/> mode a keyless client is allowed, which lets the
    /// SDK resolve an OAuth profile or workload identity federation.
    /// </summary>
    public static AnthropicClient Create(AnthropicClientSettings? settings = null)
    {
        settings ??= new AnthropicClientSettings();

        var key = Blank(settings.ApiKey);
        var token = Blank(settings.AuthToken);

        if (key is null && token is null && settings.Mode != AnthropicAuthMode.Cli)
        {
            throw new InvalidOperationException(
                "No explicit Anthropic credential was provided and ambient auto-resolution is "
                + "disabled. Supply an API key, or select the Cli auth mode to allow the SDK to "
                + "resolve an OAuth profile or workload identity federation.");
        }

        // Never assign a null credential: the SDK tracks ApiKeyExplicit/AuthTokenExplicit, and
        // assigning ApiKey = null marks it explicit and suppresses auto-resolution. A Cli-mode
        // client with no credential must be constructed bare so the SDK resolves a
        // profile/federation.
        var client = key is not null ? new AnthropicClient { ApiKey = key }
            : token is not null ? new AnthropicClient { AuthToken = token }
            : new AnthropicClient();

        // WithOptions returns the interface; the cast back to the concrete type (which carries
        // the Messages accessor) is safe here.
        var baseUrl = Blank(settings.BaseUrl);
        return baseUrl is null
            ? client
            : (AnthropicClient)client.WithOptions(options => options with { BaseUrl = baseUrl });
    }

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
}
