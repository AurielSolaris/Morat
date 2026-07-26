using System.Text;
using System.Text.RegularExpressions;

namespace Cherub.Vfs;

/// <summary>
/// A glob pattern (Hebrew <i>tavnit</i>, a pattern or mould) matched against virtual paths.
/// Supports <c>*</c> (any run within one segment), <c>**</c> (across segments), <c>?</c> (one
/// character), and <c>[abc]</c> / <c>[a-z]</c> / <c>[!abc]</c> classes.
/// </summary>
public sealed class Tavnit
{
    private readonly Regex _matcher;

    /// <param name="caseSensitive">
    /// Off by default. Virtual paths span mounts that may sit on filesystems disagreeing about
    /// case, and a search that silently misses a file because a model typed <c>readme.md</c> is
    /// worse than one that returns a near miss.
    /// </param>
    public Tavnit(string pattern, bool caseSensitive = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pattern);

        Pattern = pattern;
        var options = caseSensitive ? RegexOptions.None : RegexOptions.IgnoreCase;

        // Two seconds is far past any honest glob and well short of a hang. The pattern is
        // model-supplied, so the timeout is the backstop against a pathological one.
        _matcher = new Regex(Translate(pattern), options | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));
    }

    public string Pattern { get; }

    public bool Matches(string path) => _matcher.IsMatch(path);

    public bool Matches(VirtualPath path) => Matches(path.Canonical);

    /// <summary>
    /// Turns a glob into an anchored regex. A pattern with no leading '/' is matched against the
    /// tail of the path, so <c>*.cs</c> finds every C# file rather than only those at a mount root.
    /// </summary>
    private static string Translate(string pattern)
    {
        var regex = new StringBuilder(pattern.Length * 2);
        regex.Append(pattern[0] == VirtualPath.Separator ? "^" : "^(?:.*/)?");

        for (var i = 0; i < pattern.Length; i++)
        {
            var c = pattern[i];
            switch (c)
            {
                case '*' when i + 1 < pattern.Length && pattern[i + 1] == '*':
                    // '**/' should also match zero directories, so 'src/**/x' finds 'src/x'.
                    i++;
                    if (i + 1 < pattern.Length && pattern[i + 1] == VirtualPath.Separator)
                    {
                        i++;
                        regex.Append("(?:[^/]*/)*");
                    }
                    else
                    {
                        regex.Append(".*");
                    }

                    break;
                case '*':
                    regex.Append("[^/]*");
                    break;
                case '?':
                    regex.Append("[^/]");
                    break;
                case '[':
                    i = AppendClass(regex, pattern, i);
                    break;
                default:
                    regex.Append(Regex.Escape(c.ToString()));
                    break;
            }
        }

        return regex.Append('$').ToString();
    }

    /// <summary>Copies a character class through, returning the index of its closing bracket.</summary>
    private static int AppendClass(StringBuilder regex, string pattern, int open)
    {
        var close = pattern.IndexOf(']', open + 1);
        if (close < open + 2)
        {
            // An unclosed or empty '[' is a literal bracket, not an error: refusing the whole
            // search over it would be a worse answer than matching what was plainly typed.
            regex.Append("\\[");
            return open;
        }

        var body = pattern[(open + 1)..close];
        regex.Append('[').Append(body[0] == '!' ? '^' + body[1..] : body).Append(']');
        return close;
    }
}
