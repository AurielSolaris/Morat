using System.Text.Json;
using System.Text.Json.Nodes;

namespace Cherub.Config.Jsonx;

/// <summary>
/// Parses JSONX: JSONC (comments, trailing commas) plus JSONL (several top-level objects,
/// typically one per line). Objects are merged in order, so a later document overrides an
/// earlier one — that is what makes an appended line a valid override.
/// </summary>
public static class JsonxParser
{
    private static readonly JsonDocumentOptions DocumentOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static JsonObject Parse(string text)
    {
        var merged = new JsonObject();

        foreach (var document in ParseAll(text))
        {
            JsonxMerge.Into(merged, document);
        }

        return merged;
    }

    /// <summary>Each top-level object in the text, unmerged, in order.</summary>
    public static List<JsonObject> ParseAll(string text)
    {
        var documents = new List<JsonObject>();

        foreach (var span in JsonxScanner.Split(text))
        {
            if (JsonNode.Parse(span, nodeOptions: null, DocumentOptions) is JsonObject document)
            {
                documents.Add(document);
            }
        }

        return documents;
    }

    public static bool TryParse(string text, out JsonObject result, out string? error)
    {
        try
        {
            result = Parse(text);
            error = null;
            return true;
        }
        catch (Exception ex) when (ex is JsonException or JsonxException)
        {
            result = [];
            error = ex.Message;
            return false;
        }
    }
}
