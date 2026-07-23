namespace Cherub.OpenAI;

/// <summary>
/// Connection settings for any service speaking the OpenAI chat-completions protocol.
/// Everything that differs between vendors lives here, so one client covers them all.
/// </summary>
public sealed record OpenAIOptions
{
    /// <summary>API root, without a trailing slash — e.g. <c>https://api.openai.com/v1</c>.</summary>
    public required string BaseUrl { get; init; }

    /// <summary>Bearer token. Leave null for local servers that do not authenticate.</summary>
    public string? ApiKey { get; init; }

    /// <summary>Path appended to <see cref="BaseUrl"/> for a completion.</summary>
    public string ChatCompletionsPath { get; init; } = "/chat/completions";

    /// <summary>
    /// Newer OpenAI models reject <c>max_tokens</c> and require <c>max_completion_tokens</c>.
    /// Most other implementations only understand <c>max_tokens</c>.
    /// </summary>
    public bool UseMaxCompletionTokens { get; init; }

    /// <summary>Send <c>reasoning_effort</c>. Only OpenAI reasoning models accept it.</summary>
    public bool SendReasoningEffort { get; init; }

    /// <summary>
    /// When set, the exact request body and raw response are written to stderr for each call.
    /// The body never contains the API key (that rides in the Authorization header), so a dump
    /// is safe to share. Wired from <c>CHERUB_DEBUG</c>.
    /// </summary>
    public bool Debug { get; init; }

    /// <summary>
    /// Sampling temperature. Defaults to 0.7 rather than the provider's usual 1.0: lower
    /// temperature makes tool use and instruction-following more faithful, which matters for an
    /// agent. Sent on every request; override with <c>CHERUB_TEMPERATURE</c>.
    /// </summary>
    public double? Temperature { get; init; } = 0.7;

    /// <summary>Nucleus-sampling cutoff. Sent only when set.</summary>
    public double? TopP { get; init; }

    /// <summary>Sampling seed for reproducible runs. Sent only when set.</summary>
    public int? Seed { get; init; }

    /// <summary>Reasoning effort for thinking models (<c>low</c>/<c>medium</c>/<c>high</c>), via the OpenRouter <c>reasoning</c> map.</summary>
    public string? ReasoningEffort { get; init; }

    /// <summary>Cap on reasoning tokens, via the <c>reasoning</c> map. Sent only when set.</summary>
    public int? ReasoningMaxTokens { get; init; }

    /// <summary>Whether to exclude the reasoning trace from the response, via the <c>reasoning</c> map.</summary>
    public bool? ReasoningExclude { get; init; }

    /// <summary>
    /// Forces an output format. A bare word (<c>json_object</c>, <c>text</c>) becomes
    /// <c>{"type":"..."}</c>; a value starting with <c>{</c> is passed through as a raw
    /// <c>response_format</c> object (e.g. a full <c>json_schema</c>). Sent only when set.
    /// </summary>
    public string? ResponseFormat { get; init; }

    /// <summary>Extra headers — OpenRouter's attribution headers, a vendor's project id, and so on.</summary>
    public IReadOnlyDictionary<string, string> Headers { get; init; } =
        new Dictionary<string, string>();

    public TimeSpan Timeout { get; init; } = TimeSpan.FromMinutes(5);

    public Uri Endpoint => new($"{BaseUrl.TrimEnd('/')}{ChatCompletionsPath}");

    /// <summary>The `GET /models` endpoint most OpenAI-compatible servers expose.</summary>
    public Uri ModelsEndpoint => new($"{BaseUrl.TrimEnd('/')}/models");
}
