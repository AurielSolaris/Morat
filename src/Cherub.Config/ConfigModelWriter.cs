using System.Text.RegularExpressions;

namespace Cherub.Config;

/// <summary>
/// Persists a model change to config.cfg — and only the model. The provider (and everything
/// else) is left untouched; switching provider stays a manual edit.
/// </summary>
public static partial class ConfigModelWriter
{
    /// <summary>
    /// Writes <paramref name="model"/> as the config's model. Tries an in-place edit of the
    /// existing value first so comments and formatting survive; if that can't be verified,
    /// falls back to a full rewrite (which preserves every setting but not comments). Also
    /// regenerates env.cfg so the two files stay in sync.
    /// </summary>
    public static void SetModel(ConfigPaths paths, string model)
    {
        var text = File.Exists(paths.UserConfig) ? File.ReadAllText(paths.UserConfig) : "{}";

        var updated = TrySurgicalEdit(text, model);
        if (updated is null || !VerifyModel(updated, model))
        {
            // Full rewrite: round-trips all settings via CherubConfig, comments excepted.
            var config = ConfigLoader.Load(text) with { Model = model };
            updated = ConfigWriter.ToConfigText(config);
        }

        WriteAtomic(paths.UserConfig, updated);
        EnvRepair.Repair(paths);
    }

    /// <summary>Replaces the value of the last top-level <c>"model"</c> string, or null if absent.</summary>
    public static string? TrySurgicalEdit(string text, string model)
    {
        var matches = ModelKey().Matches(text);
        if (matches.Count == 0)
        {
            return null;
        }

        // Last match wins: a later JSONL object overrides an earlier one, so the effective
        // model is the last one written.
        var match = matches[^1];
        var value = model.Replace("\\", "\\\\").Replace("\"", "\\\"");
        return text[..match.Index]
            + match.Groups[1].Value + value + match.Groups[3].Value
            + text[(match.Index + match.Length)..];
    }

    private static bool VerifyModel(string text, string model)
    {
        try
        {
            return ConfigLoader.Load(text).Model == model;
        }
        catch (Exception ex) when (ex is Jsonx.JsonxException or System.Text.Json.JsonException)
        {
            return false;
        }
    }

    private static void WriteAtomic(string path, string text)
    {
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, text);
        File.Move(temporary, path, overwrite: true);
    }

    // "model" : "<value>" — the literal key with both quotes can't match inside another key
    // such as "some_model"; the value group handles escaped quotes.
    [GeneratedRegex("(\"model\"\\s*:\\s*\")((?:[^\"\\\\]|\\\\.)*)(\")")]
    private static partial Regex ModelKey();
}
