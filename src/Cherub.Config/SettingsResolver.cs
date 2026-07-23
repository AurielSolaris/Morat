using System.Globalization;

namespace Cherub.Config;

/// <summary>
/// Resolves a setting by name across the layers, highest precedence first: the process
/// environment, then the generated env.cfg. An explicit environment variable always wins so
/// a one-off override never requires editing a file.
/// </summary>
public sealed class SettingsResolver
{
    private readonly EnvConfig _env;
    private readonly Func<string, string?> _environment;

    public SettingsResolver(EnvConfig env, Func<string, string?>? environment = null)
    {
        _env = env ?? EnvConfig.Empty;
        _environment = environment ?? Environment.GetEnvironmentVariable;
    }

    public string? Get(string key)
    {
        var fromEnvironment = _environment(key);
        if (!string.IsNullOrWhiteSpace(fromEnvironment))
        {
            return fromEnvironment;
        }

        return _env.Values.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value
            : null;
    }

    public string Get(string key, string fallback) => Get(key) ?? fallback;

    public int GetInt(string key, int fallback) =>
        int.TryParse(Get(key), out var value) ? value : fallback;

    public int? GetIntOrNull(string key) =>
        int.TryParse(Get(key), out var value) ? value : null;

    public bool GetBool(string key, bool fallback) =>
        bool.TryParse(Get(key), out var value) ? value : fallback;

    public bool? GetBoolOrNull(string key) =>
        bool.TryParse(Get(key), out var value) ? value : null;

    /// <summary>Parses a decimal number with invariant formatting so "0.7" reads the same in any locale.</summary>
    public double? GetDouble(string key) =>
        double.TryParse(Get(key), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : null;

    public IReadOnlyList<string> GetList(string key) =>
        Get(key) is { } value
            ? [.. value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)]
            : [];

    /// <summary>
    /// The name of the environment variable a key was found in, or null if none holds one.
    /// Order: the variable config.cfg nominated, then CHERUB_API_KEY, then the optional
    /// provider-standard fallback (e.g. ANTHROPIC_API_KEY). The key value is never persisted.
    /// </summary>
    public string? ResolveApiKeySource(string? fallbackVariable = null)
    {
        var named = Get("CHERUB_API_KEY_ENV");
        if (!string.IsNullOrWhiteSpace(named) && NonEmpty(_environment(named)))
        {
            return named;
        }

        if (NonEmpty(_environment("CHERUB_API_KEY")))
        {
            return "CHERUB_API_KEY";
        }

        return !string.IsNullOrWhiteSpace(fallbackVariable) && NonEmpty(_environment(fallbackVariable))
            ? fallbackVariable
            : null;
    }

    /// <summary>The API key value from <see cref="ResolveApiKeySource"/>, or null.</summary>
    public string? ResolveApiKey(string? fallbackVariable = null)
    {
        var source = ResolveApiKeySource(fallbackVariable);
        return source is null ? null : _environment(source);
    }

    private static bool NonEmpty(string? value) => !string.IsNullOrWhiteSpace(value);
}
