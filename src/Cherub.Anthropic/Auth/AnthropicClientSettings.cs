namespace Cherub.Anthropic.Auth;

/// <summary>
/// Explicit inputs for client construction. In the default <see cref="AnthropicAuthMode.Explicit"/>
/// mode a key (or token) is required and no ambient credential is ever used; switch to
/// <see cref="AnthropicAuthMode.Cli"/> to opt into SDK auto-resolution.
/// </summary>
public sealed record AnthropicClientSettings
{
    public string? ApiKey { get; init; }

    /// <summary>A bearer token, as issued by `ant auth print-credentials --access-token`.</summary>
    public string? AuthToken { get; init; }

    public string? BaseUrl { get; init; }

    public AnthropicAuthMode Mode { get; init; } = AnthropicAuthMode.Explicit;
}
