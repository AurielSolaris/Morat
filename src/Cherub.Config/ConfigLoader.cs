using System.Text.Json.Nodes;
using Cherub.Config.Jsonx;

namespace Cherub.Config;

/// <summary>Reads config.cfg into a <see cref="CherubConfig"/>.</summary>
public static class ConfigLoader
{
    public static CherubConfig LoadOrDefault(ConfigPaths paths) =>
        File.Exists(paths.UserConfig) ? Load(File.ReadAllText(paths.UserConfig)) : new CherubConfig();

    public static CherubConfig Load(string text)
    {
        if (!JsonxParser.TryParse(text, out var root, out var error))
        {
            throw new JsonxException($"{ConfigPaths.UserConfigFileName} is not valid JSONX: {error}");
        }

        var http = root["http"] as JsonObject ?? [];
        var reasoning = root["reasoning"] as JsonObject ?? [];
        var shomer = root["shomer"] as JsonObject ?? [];
        var workspace = root["workspace"] as JsonObject ?? [];

        return new CherubConfig
        {
            Provider = String(root, "provider"),
            Model = String(root, "model"),
            BaseUrl = String(root, "baseUrl"),
            ApiKeyEnv = String(root, "apiKeyEnv"),
            AnthropicAuth = String(root, "anthropicAuth"),
            Effort = String(root, "effort"),
            MaxTokens = Int(root, "maxTokens"),
            MaxIterations = Int(root, "maxIterations"),
            Thinking = Bool(root, "thinking"),
            Temperature = Double(root, "temperature"),
            TopP = Double(root, "topP"),
            Seed = Int(root, "seed"),
            AppUrl = String(root, "appUrl"),
            ResponseFormat = String(root, "responseFormat"),
            Reasoning = new ReasoningConfig
            {
                Effort = String(reasoning, "effort"),
                MaxTokens = Int(reasoning, "maxTokens"),
                Exclude = Bool(reasoning, "exclude"),
            },
            Http = new HttpToolConfig
            {
                MaxResponseBytes = Int(http, "maxResponseBytes"),
                TimeoutSeconds = Int(http, "timeoutSeconds"),
                AllowPrivateNetwork = Bool(http, "allowPrivateNetwork"),
                AllowedHosts = Strings(http, "allowedHosts"),
            },
            Shomer = new ShomerToolConfig
            {
                ConsentTimeoutSeconds = Int(shomer, "consentTimeoutSeconds"),
                AlwaysAllow = Strings(shomer, "alwaysAllow"),
                Shell = Bool(shomer, "shell"),
                ShellTimeoutSeconds = Int(shomer, "shellTimeoutSeconds"),
            },
            Workspace = new WorkspaceConfig
            {
                Staged = Bool(workspace, "staged"),
            },
        };
    }

    private static string? String(JsonObject node, string key) =>
        node[key] is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    private static int? Int(JsonObject node, string key) =>
        node[key] is JsonValue value && value.TryGetValue<int>(out var number) ? number : null;

    private static double? Double(JsonObject node, string key) =>
        node[key] is JsonValue value && value.TryGetValue<double>(out var number) ? number : null;

    private static bool? Bool(JsonObject node, string key) =>
        node[key] is JsonValue value && value.TryGetValue<bool>(out var flag) ? flag : null;

    private static IReadOnlyList<string> Strings(JsonObject node, string key) =>
        node[key] is not JsonArray array
            ? []
            : [.. array.OfType<JsonValue>()
                .Select(v => v.TryGetValue<string>(out var text) ? text : null)
                .OfType<string>()];
}
