using System.Text.Json.Nodes;

namespace Cherub.Config.Jsonx;

/// <summary>Deep-merges one JSONX document over another.</summary>
public static class JsonxMerge
{
    /// <summary>
    /// Objects merge key by key; everything else replaces. Arrays replace rather than
    /// concatenate so a later document can shorten a list — appending would make removal
    /// impossible.
    /// </summary>
    public static void Into(JsonObject target, JsonObject source)
    {
        foreach (var (key, value) in source)
        {
            if (target[key] is JsonObject existing && value is JsonObject incoming)
            {
                Into(existing, incoming);
                continue;
            }

            target[key] = value?.DeepClone();
        }
    }
}
