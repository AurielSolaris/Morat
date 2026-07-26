using System.Text.RegularExpressions;

namespace Cherub.Vfs;

/// <summary>
/// The covering (Hebrew <i>seter</i>, a hiding place): rewrites host paths back into virtual ones
/// in text that came from outside the VFS.
///
/// Shell output is the hole in the privacy guarantee — a compiler error or a stack trace names
/// the real directory, and the whole point of the mount table is that the model never learns it.
/// This closes the hole for the roots we know about. It is a best effort over free text, not a
/// proof: a program that prints a path in some form we do not recognise will still leak it, which
/// is one more reason execution is gated.
/// </summary>
public sealed class Seter
{
    private readonly (Regex Matcher, string Mount)[] _covers;

    public Seter(VfsMountTable mounts)
    {
        ArgumentNullException.ThrowIfNull(mounts);

        // Longest root first: with one mount nested inside another, the inner root has to win or
        // the outer one rewrites its prefix and leaves the rest of the host path exposed.
        _covers = [.. mounts.Mounts
            .Select(m => (Root: m.ToHostPath(VirtualPath.Parse($"/{m.Name}")), Mount: m))
            .OrderByDescending(x => x.Root.Length)
            .Select(x => (
                Matcher: new Regex(
                    PatternFor(x.Root),
                    x.Mount.CaseSensitive ? RegexOptions.None : RegexOptions.IgnoreCase,
                    TimeSpan.FromSeconds(2)),
                Mount: x.Mount.Name))];
    }

    /// <summary>Returns <paramref name="text"/> with every recognised host path made virtual.</summary>
    public string Conceal(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text;
        }

        foreach (var (matcher, mount) in _covers)
        {
            text = matcher.Replace(text, match => Rewrite(match, mount));
        }

        return text;
    }

    private static string Rewrite(Match match, string mount)
    {
        var tail = match.Groups["tail"].Value.Replace('\\', VirtualPath.Separator);
        return $"{VirtualPath.Separator}{mount}{tail}";
    }

    /// <summary>
    /// Matches the root under either separator, plus whatever path follows it. The tail stops at
    /// whitespace and quoting characters, which is where a path in a diagnostic message ends.
    /// </summary>
    private static string PatternFor(string root)
    {
        var segments = root.Split('\\', VirtualPath.Separator).Select(Regex.Escape);
        return string.Join(@"[\\/]", segments) + @"(?<tail>[^\s""'<>|;:,]*)";
    }
}
