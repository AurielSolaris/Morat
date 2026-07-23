using System.Text;

namespace Cherub.Config;

/// <summary>
/// The generated, program-facing view of the configuration: flat KEY=VALUE lines using the
/// same names as the CHERUB_* environment variables, so the agent reads one vocabulary
/// whether a value came from the environment or from this file.
/// </summary>
public sealed record EnvConfig(IReadOnlyDictionary<string, string> Values, string? SourceHash)
{
    public const string SourceHashKey = "# source-sha256: ";

    private const string Banner = """
        # GENERATED FILE - do not edit by hand.
        # Every value here is derived from config.cfg. Delete this file or run
        #   cherub repair-env
        # to rebuild it. Nothing is lost by doing so; config.cfg is the source of truth.
        """;

    public static EnvConfig Empty { get; } = new(new Dictionary<string, string>(), null);

    public string Serialize()
    {
        var text = new StringBuilder(Banner).Append('\n');
        text.Append(SourceHashKey).Append(SourceHash ?? string.Empty).Append('\n').Append('\n');

        foreach (var (key, value) in Values.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            text.Append(key).Append('=').Append(value).Append('\n');
        }

        return text.ToString();
    }

    /// <summary>
    /// Strict on purpose: a malformed line means the file is corrupt, and the caller should
    /// regenerate rather than run on a half-read configuration.
    /// </summary>
    public static bool TryParse(string text, out EnvConfig config, out string? error)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        string? hash = null;
        var lineNumber = 0;

        foreach (var raw in text.Split('\n'))
        {
            lineNumber++;
            var line = raw.Trim();

            if (line.StartsWith(SourceHashKey, StringComparison.Ordinal))
            {
                hash = line[SourceHashKey.Length..].Trim();
                continue;
            }

            if (line.Length == 0 || line[0] == '#')
            {
                continue;
            }

            var split = line.IndexOf('=');
            if (split <= 0)
            {
                config = Empty;
                error = $"line {lineNumber} is not a KEY=VALUE pair: '{line}'";
                return false;
            }

            values[line[..split].Trim()] = line[(split + 1)..].Trim();
        }

        config = new EnvConfig(values, string.IsNullOrEmpty(hash) ? null : hash);
        error = null;
        return true;
    }
}
