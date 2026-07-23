using System.Text.Json;
using System.Text.Json.Serialization;

namespace Cherub.Sessions;

/// <summary>
/// Reads and writes <see cref="ConversationRecord"/> files in one directory, one JSON file per
/// conversation named by its id. Files are indented and human-readable on purpose — the history
/// is meant to be committable and inspectable, not opaque.
/// </summary>
public sealed class ConversationStore
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly string _directory;

    public ConversationStore(string directory) => _directory = directory;

    /// <summary>A fresh, sortable, typable id: <c>yyyyMMdd-HHmmss-xx</c>. The suffix avoids a
    /// collision when two conversations start in the same second.</summary>
    public string NewId()
    {
        const string alphabet = "0123456789abcdefghijklmnopqrstuvwxyz";
        var suffix = new string([alphabet[Random.Shared.Next(36)], alphabet[Random.Shared.Next(36)]]);
        return $"{DateTime.Now:yyyyMMdd-HHmmss}-{suffix}";
    }

    public void Save(ConversationRecord record)
    {
        Directory.CreateDirectory(_directory);
        var path = PathFor(record.Id);
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(record, Json));
        File.Move(temporary, path, overwrite: true);
    }

    public ConversationRecord? Load(string id)
    {
        var path = PathFor(id);
        return File.Exists(path) ? Read(path) : null;
    }

    /// <summary>All saved conversations, newest activity first. Corrupt files are skipped, not fatal.</summary>
    public IReadOnlyList<ConversationRecord> List()
    {
        if (!Directory.Exists(_directory))
        {
            return [];
        }

        var records = new List<ConversationRecord>();
        foreach (var file in Directory.EnumerateFiles(_directory, "*.json"))
        {
            if (Read(file) is { } record)
            {
                records.Add(record);
            }
        }

        records.Sort((a, b) => b.Updated.CompareTo(a.Updated));
        return records;
    }

    /// <summary>Resolves a full id or an unambiguous prefix to a stored id, or null if none/ambiguous.</summary>
    public string? Resolve(string idOrPrefix)
    {
        if (string.IsNullOrWhiteSpace(idOrPrefix) || !Directory.Exists(_directory))
        {
            return null;
        }

        var ids = Directory.EnumerateFiles(_directory, "*.json")
            .Select(Path.GetFileNameWithoutExtension)
            .OfType<string>()
            .ToList();

        if (ids.Contains(idOrPrefix, StringComparer.Ordinal))
        {
            return idOrPrefix;
        }

        var matches = ids.Where(id => id.StartsWith(idOrPrefix, StringComparison.Ordinal)).ToList();
        return matches.Count == 1 ? matches[0] : null;
    }

    private static ConversationRecord? Read(string path)
    {
        try
        {
            return JsonSerializer.Deserialize<ConversationRecord>(File.ReadAllText(path), Json);
        }
        catch (Exception ex) when (ex is JsonException or IOException)
        {
            return null;
        }
    }

    // An id becomes a filename, so it must be a single path segment — never a traversal.
    private string PathFor(string id)
    {
        if (string.IsNullOrWhiteSpace(id) || Path.GetFileName(id) != id)
        {
            throw new ArgumentException($"'{id}' is not a valid conversation id.", nameof(id));
        }

        return Path.Combine(_directory, id + ".json");
    }
}
