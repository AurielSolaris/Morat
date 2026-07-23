using System.Text.Json;
using Anthropic.Models.Messages;
using Cherub.Core.Tools;

namespace Cherub.Anthropic;

/// <summary>Translates <see cref="ToolSchema"/> into the wire tool definitions.</summary>
internal static class AnthropicToolMapper
{
    public static List<ToolUnion> ToToolUnions(IReadOnlyList<ToolSchema> schemas)
    {
        var tools = new List<ToolUnion>(schemas.Count);
        foreach (var schema in schemas)
        {
            tools.Add(new Tool
            {
                Name = schema.Name,
                Description = schema.Description,
                InputSchema = new InputSchema
                {
                    Properties = ParseProperties(schema.PropertiesJson),
                    Required = [.. schema.Required],
                },
            });
        }

        return tools;
    }

    private static Dictionary<string, JsonElement> ParseProperties(string propertiesJson)
    {
        if (string.IsNullOrWhiteSpace(propertiesJson))
        {
            return [];
        }

        return JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(propertiesJson) ?? [];
    }
}
