using System.Text.Json;

namespace Cherub.Core.Conversation;

/// <summary>A model's request to run a tool. <paramref name="Input"/> is the raw JSON argument object.</summary>
public sealed record ToolInvocation(string Id, string Name, JsonElement Input)
{
    public T? Bind<T>(JsonSerializerOptions? options = null) =>
        Input.Deserialize<T>(options ?? DefaultOptions);

    public string? GetString(string property) =>
        Input.ValueKind == JsonValueKind.Object && Input.TryGetProperty(property, out var value)
            ? value.ValueKind == JsonValueKind.String ? value.GetString() : value.ToString()
            : null;

    public static ToolInvocation FromJson(string id, string name, string argumentsJson) =>
        new(id, name, JsonDocument.Parse(argumentsJson).RootElement.Clone());

    public static readonly JsonSerializerOptions DefaultOptions = new(JsonSerializerDefaults.Web);
}
