using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Cherub.Config;

/// <summary>
/// Serializes a <see cref="CherubConfig"/> back to config.cfg text. Used by first-run setup
/// to persist the user's answers. Only the non-default fields are written, and — like every
/// other path — no secret is ever emitted: the API key lives in an environment variable and
/// only its name (<see cref="CherubConfig.ApiKeyEnv"/>) is stored.
/// </summary>
public static class ConfigWriter
{
    private const string Header =
        "// Cherub configuration - JSONX (JSONC + JSONL).\n"
        + "// Written by `cherub setup`. Safe to hand-edit; comments and trailing commas are fine.\n"
        + "// No API key is stored here - only the name of the variable that holds it.\n";

    public static string ToConfigText(CherubConfig config)
    {
        var fields = new List<string>();

        Add(fields, "provider", config.Provider);
        Add(fields, "model", config.Model);
        Add(fields, "baseUrl", config.BaseUrl);
        Add(fields, "apiKeyEnv", config.ApiKeyEnv);
        Add(fields, "anthropicAuth", config.AnthropicAuth);
        Add(fields, "effort", config.Effort);
        Add(fields, "maxTokens", config.MaxTokens);
        Add(fields, "maxIterations", config.MaxIterations);
        Add(fields, "thinking", config.Thinking);
        Add(fields, "temperature", config.Temperature);
        Add(fields, "topP", config.TopP);
        Add(fields, "seed", config.Seed);
        Add(fields, "appUrl", config.AppUrl);
        Add(fields, "responseFormat", config.ResponseFormat);

        // The reasoning and http sections are round-tripped too, so a rewrite never drops them.
        if (ReasoningObject(config.Reasoning) is { } reasoning)
        {
            fields.Add(reasoning);
        }

        if (HttpObject(config.Http) is { } http)
        {
            fields.Add(http);
        }

        var body = fields.Count == 0
            ? "{}"
            : "{\n" + string.Join(",\n", fields.Select(f => "  " + f)) + ",\n}";

        return Header + "\n" + body + "\n";
    }

    public static void Write(ConfigPaths paths, CherubConfig config)
    {
        Directory.CreateDirectory(paths.Root);

        // Written via a temp file so an interrupted write cannot truncate an existing config.
        var temporary = paths.UserConfig + ".tmp";
        File.WriteAllText(temporary, ToConfigText(config));
        File.Move(temporary, paths.UserConfig, overwrite: true);
    }

    private static void Add(List<string> fields, string key, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            fields.Add($"\"{key}\": {JsonSerializer.Serialize(value)}");
        }
    }

    private static void Add(List<string> fields, string key, int? value)
    {
        if (value is not null)
        {
            fields.Add($"\"{key}\": {value.Value}");
        }
    }

    private static void Add(List<string> fields, string key, bool? value)
    {
        if (value is not null)
        {
            fields.Add($"\"{key}\": {(value.Value ? "true" : "false")}");
        }
    }

    private static void Add(List<string> fields, string key, double? value)
    {
        if (value is not null)
        {
            fields.Add($"\"{key}\": {value.Value.ToString(CultureInfo.InvariantCulture)}");
        }
    }

    private static string? ReasoningObject(ReasoningConfig reasoning)
    {
        var items = new List<string>();

        if (!string.IsNullOrWhiteSpace(reasoning.Effort))
        {
            items.Add($"\"effort\": {JsonSerializer.Serialize(reasoning.Effort)}");
        }

        if (reasoning.MaxTokens is { } maxTokens)
        {
            items.Add($"\"maxTokens\": {maxTokens}");
        }

        if (reasoning.Exclude is { } exclude)
        {
            items.Add($"\"exclude\": {(exclude ? "true" : "false")}");
        }

        return items.Count == 0 ? null : "\"reasoning\": { " + string.Join(", ", items) + " }";
    }

    private static string? HttpObject(HttpToolConfig http)
    {
        var items = new List<string>();

        if (http.MaxResponseBytes is { } bytes)
        {
            items.Add($"\"maxResponseBytes\": {bytes}");
        }

        if (http.TimeoutSeconds is { } timeout)
        {
            items.Add($"\"timeoutSeconds\": {timeout}");
        }

        if (http.AllowPrivateNetwork is { } allow)
        {
            items.Add($"\"allowPrivateNetwork\": {(allow ? "true" : "false")}");
        }

        if (http.AllowedHosts.Count > 0)
        {
            var hosts = string.Join(", ", http.AllowedHosts.Select(h => JsonSerializer.Serialize(h)));
            items.Add($"\"allowedHosts\": [{hosts}]");
        }

        return items.Count == 0 ? null : "\"http\": { " + string.Join(", ", items) + " }";
    }
}
