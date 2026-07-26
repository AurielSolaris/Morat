namespace Cherub.Config;

/// <summary>
/// The user-facing configuration, as read from config.cfg. Every field is optional; an
/// absent value means "fall back to the built-in default".
/// </summary>
public sealed record CherubConfig
{
    public string? Provider { get; init; }

    public string? Model { get; init; }

    public string? BaseUrl { get; init; }

    /// <summary>
    /// The <em>name</em> of the environment variable holding the API key — never the key
    /// itself. Secrets stay out of both config files so neither can leak one.
    /// </summary>
    public string? ApiKeyEnv { get; init; }

    /// <summary>
    /// Anthropic auth policy: <c>explicit</c> (default — use only a key you provide) or
    /// <c>cli</c> (opt in to your `ant` login / federation). See <c>DOCS/authentication.md</c>.
    /// </summary>
    public string? AnthropicAuth { get; init; }

    public string? Effort { get; init; }

    public int? MaxTokens { get; init; }

    public int? MaxIterations { get; init; }

    public bool? Thinking { get; init; }

    /// <summary>Sampling temperature. Defaults to 0.7 for the OpenAI-protocol providers when unset.</summary>
    public double? Temperature { get; init; }

    /// <summary>Nucleus-sampling cutoff (top_p).</summary>
    public double? TopP { get; init; }

    /// <summary>Sampling seed for reproducible runs.</summary>
    public int? Seed { get; init; }

    /// <summary>Site URL sent as the OpenRouter <c>HTTP-Referer</c> attribution header.</summary>
    public string? AppUrl { get; init; }

    /// <summary>Forced output format for the OpenAI-protocol providers (e.g. <c>json_object</c>).</summary>
    public string? ResponseFormat { get; init; }

    public ReasoningConfig Reasoning { get; init; } = new();

    public HttpToolConfig Http { get; init; } = new();

    public ShomerToolConfig Shomer { get; init; } = new();

    public WorkspaceConfig Workspace { get; init; } = new();
}
