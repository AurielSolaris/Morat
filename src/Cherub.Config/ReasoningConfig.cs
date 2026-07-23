namespace Cherub.Config;

/// <summary>
/// The <c>reasoning</c> section of config.cfg — thinking-model controls for the OpenAI-protocol
/// providers (OpenRouter's <c>reasoning</c> map). Every field is optional.
/// </summary>
public sealed record ReasoningConfig
{
    /// <summary><c>low</c> / <c>medium</c> / <c>high</c>.</summary>
    public string? Effort { get; init; }

    public int? MaxTokens { get; init; }

    /// <summary>Exclude the reasoning trace from the response body.</summary>
    public bool? Exclude { get; init; }
}
