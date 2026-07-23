using Cherub.Anthropic;
using Cherub.Anthropic.Auth;
using Cherub.Config;
using Cherub.Core.Abstractions;
using Cherub.Core.Agents;
using Cherub.OpenAI;

namespace Cherub.Cli;

/// <summary>
/// Resolves the backend from the layered settings. Anthropic uses its native Messages API;
/// everything else goes through the OpenAI chat-completions protocol.
/// </summary>
public static class ProviderCatalog
{
    public const string DefaultProvider = "anthropic";

    public static IReadOnlyList<string> Names =>
        ["anthropic", "openai", "gemini", "mistral", "openrouter", "ollama", "llamacpp", "custom"];

    public static string Selected(SettingsResolver settings) =>
        settings.Get("CHERUB_PROVIDER", DefaultProvider).Trim().ToLowerInvariant();

    public const string AnthropicKeyVariable = "ANTHROPIC_API_KEY";

    /// <summary>Default check for whether the SDK could resolve an `ant` login / federation.</summary>
    public static bool AntLoginPresent() => AnthropicCredentialResolver.Diagnose().HasCredential;

    public static IAgentModel Create(
        string provider,
        SettingsResolver settings,
        Func<bool>? cliCredentialPresent = null)
    {
        var apiKey = settings.ResolveApiKey();
        var baseUrl = settings.Get("CHERUB_BASE_URL");
        var debug = settings.GetBool("CHERUB_DEBUG", false);
        var appUrl = settings.Get("CHERUB_APP_URL");

        OpenAIChatModel OpenAi(OpenAIOptions options) => new(options with
        {
            Debug = debug,
            // options.Temperature is the preset default (0.7); config/env override it if set.
            Temperature = settings.GetDouble("CHERUB_TEMPERATURE") ?? options.Temperature,
            TopP = settings.GetDouble("CHERUB_TOP_P"),
            Seed = settings.GetIntOrNull("CHERUB_SEED"),
            ReasoningEffort = settings.Get("CHERUB_REASONING_EFFORT"),
            ReasoningMaxTokens = settings.GetIntOrNull("CHERUB_REASONING_MAX_TOKENS"),
            ReasoningExclude = settings.GetBoolOrNull("CHERUB_REASONING_EXCLUDE"),
            ResponseFormat = settings.Get("CHERUB_RESPONSE_FORMAT"),
            Headers = WithReferer(options.Headers, appUrl),
        });

        return provider switch
        {
            "anthropic" => CreateAnthropic(settings, baseUrl, cliCredentialPresent ?? AntLoginPresent),
            "openai" => OpenAi(OpenAIProviders.OpenAI(apiKey)),
            "gemini" => OpenAi(OpenAIProviders.Gemini(apiKey)),
            "mistral" => OpenAi(OpenAIProviders.Mistral(apiKey)),
            "openrouter" => OpenAi(OpenAIProviders.OpenRouter(apiKey)),
            "ollama" => OpenAi(OpenAIProviders.Ollama(baseUrl)),
            "llamacpp" => OpenAi(OpenAIProviders.LlamaCpp(baseUrl)),
            "custom" => OpenAi(OpenAIProviders.Custom(
                baseUrl ?? throw new InvalidOperationException(
                    "Set baseUrl in config.cfg (or CHERUB_BASE_URL) for the 'custom' provider."),
                apiKey)),
            _ => throw new InvalidOperationException(Unknown(provider)),
        };
    }

    /// <summary>
    /// Only Anthropic has a default model id. Guessing at another vendor's catalogue would
    /// be the same fabrication the agent's own system prompt forbids.
    /// </summary>
    public static string ResolveModel(string provider, SettingsResolver settings)
    {
        // Checked first: otherwise an unknown provider is reported as a missing model,
        // which sends the user off fixing the wrong setting.
        if (!Names.Contains(provider))
        {
            throw new InvalidOperationException(Unknown(provider));
        }

        var model = settings.Get("CHERUB_MODEL");
        if (!string.IsNullOrWhiteSpace(model))
        {
            return model;
        }

        return provider == DefaultProvider
            ? AgentOptions.DefaultModel
            : throw new InvalidOperationException(
                $"Set \"model\" in config.cfg (or CHERUB_MODEL) to the model id to run on '{provider}'.");
    }

    /// <summary>Reads the Anthropic auth mode from settings; defaults to explicit.</summary>
    public static AnthropicAuthMode AnthropicMode(SettingsResolver settings) =>
        Enum.TryParse<AnthropicAuthMode>(settings.Get("CHERUB_ANTHROPIC_AUTH"), ignoreCase: true, out var mode)
            ? mode
            : AnthropicAuthMode.Explicit;

    private static IAgentModel CreateAnthropic(SettingsResolver settings, string? baseUrl, Func<bool> cliCredentialPresent)
    {
        var mode = AnthropicMode(settings);
        var key = settings.ResolveApiKey(AnthropicKeyVariable);

        // Fail fast, before a session starts, rather than with a mid-turn 401.
        if (mode == AnthropicAuthMode.Explicit && string.IsNullOrWhiteSpace(key))
        {
            throw new InvalidOperationException(
                "No Anthropic API key. Cherub does not use ambient credentials by default. "
                + $"Set {AnthropicKeyVariable} (or CHERUB_API_KEY), or point \"apiKeyEnv\" in "
                + $"{ConfigPaths.UserConfigFileName} at the variable holding your key. To use an "
                + "`ant` CLI login instead, set \"anthropicAuth\": \"cli\".");
        }

        // Cli mode leans on the SDK resolving an `ant` login / federation. Confirm one exists
        // now instead of letting a keyless request 401 mid-turn.
        if (mode == AnthropicAuthMode.Cli && string.IsNullOrWhiteSpace(key) && !cliCredentialPresent())
        {
            throw new InvalidOperationException(
                "\"anthropicAuth\" is \"cli\", but no Claude Code / `ant` CLI login, federation, "
                + "or ambient credential was found. Sign in with one of those, or switch to an API "
                + $"key: set \"anthropicAuth\": \"explicit\" and {AnthropicKeyVariable}. Run "
                + "`cherub auth` to see what Cherub can find.");
        }

        return new AnthropicAgentModel(new AnthropicClientSettings
        {
            ApiKey = key,
            BaseUrl = baseUrl,
            Mode = mode,
        });
    }

    // OpenRouter reads HTTP-Referer for attribution/rankings; harmless to other endpoints. Added
    // here rather than in the preset so it only appears when the user configured an app URL.
    private static IReadOnlyDictionary<string, string> WithReferer(
        IReadOnlyDictionary<string, string> headers,
        string? appUrl)
    {
        if (string.IsNullOrWhiteSpace(appUrl))
        {
            return headers;
        }

        return new Dictionary<string, string>(headers, StringComparer.Ordinal) { ["HTTP-Referer"] = appUrl };
    }

    private static string Unknown(string provider) =>
        $"Unknown provider '{provider}'. Known providers: {string.Join(", ", Names)}.";
}
