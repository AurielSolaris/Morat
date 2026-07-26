using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Cherub.Config;

/// <summary>Derives the generated env.cfg from the user's config.cfg.</summary>
public static class EnvConfigBuilder
{
    public static EnvConfig Build(CherubConfig config, string sourceText)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);

        Set(values, "CHERUB_PROVIDER", config.Provider);
        Set(values, "CHERUB_MODEL", config.Model);
        Set(values, "CHERUB_BASE_URL", config.BaseUrl);
        Set(values, "CHERUB_EFFORT", config.Effort);
        Set(values, "CHERUB_MAX_TOKENS", config.MaxTokens?.ToString());
        Set(values, "CHERUB_MAX_ITERATIONS", config.MaxIterations?.ToString());
        Set(values, "CHERUB_THINKING", Flag(config.Thinking));

        Set(values, "CHERUB_TEMPERATURE", config.Temperature?.ToString(CultureInfo.InvariantCulture));
        Set(values, "CHERUB_TOP_P", config.TopP?.ToString(CultureInfo.InvariantCulture));
        Set(values, "CHERUB_SEED", config.Seed?.ToString());
        Set(values, "CHERUB_APP_URL", config.AppUrl);
        Set(values, "CHERUB_RESPONSE_FORMAT", config.ResponseFormat);
        Set(values, "CHERUB_REASONING_EFFORT", config.Reasoning.Effort);
        Set(values, "CHERUB_REASONING_MAX_TOKENS", config.Reasoning.MaxTokens?.ToString());
        Set(values, "CHERUB_REASONING_EXCLUDE", Flag(config.Reasoning.Exclude));

        // The variable's name, never its value: the key itself is read from the process
        // environment at run time so it is never written to disk.
        Set(values, "CHERUB_API_KEY_ENV", config.ApiKeyEnv);
        Set(values, "CHERUB_ANTHROPIC_AUTH", config.AnthropicAuth);

        Set(values, "CHERUB_HTTP_MAX_RESPONSE_BYTES", config.Http.MaxResponseBytes?.ToString());
        Set(values, "CHERUB_HTTP_TIMEOUT_SECONDS", config.Http.TimeoutSeconds?.ToString());
        Set(values, "CHERUB_HTTP_ALLOW_PRIVATE_NETWORK", Flag(config.Http.AllowPrivateNetwork));
        Set(
            values,
            "CHERUB_HTTP_ALLOWED_HOSTS",
            config.Http.AllowedHosts.Count == 0 ? null : string.Join(',', config.Http.AllowedHosts));

        Set(values, "CHERUB_STAGED", Flag(config.Workspace.Staged));
        Set(values, "CHERUB_CONSENT_TIMEOUT_SECONDS", config.Shomer.ConsentTimeoutSeconds?.ToString());
        Set(values, "CHERUB_SHELL", Flag(config.Shomer.Shell));
        Set(values, "CHERUB_SHELL_TIMEOUT_SECONDS", config.Shomer.ShellTimeoutSeconds?.ToString());
        Set(
            values,
            "CHERUB_ALWAYS_ALLOW",
            config.Shomer.AlwaysAllow.Count == 0 ? null : string.Join(',', config.Shomer.AlwaysAllow));

        return new EnvConfig(values, Hash(sourceText));
    }

    public static string Hash(string text) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text ?? string.Empty)));

    private static void Set(Dictionary<string, string> values, string key, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            values[key] = value;
        }
    }

    private static string? Flag(bool? value) => value is null ? null : value.Value ? "true" : "false";
}
