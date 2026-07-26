using System.Security.Cryptography;
using System.Text;

namespace Cherub.Tools.Masoret;

/// <summary>
/// A file's revision mark (Hebrew <i>siman</i>, a sign). The Masoretes guarded scripture from
/// scribal drift by counting it; this is the same trick with SHA-256. <c>fs_read</c> hands the
/// mark out, <c>fs_edit</c> demands it back, and an edit written against a version of the file
/// that no longer exists fails loudly instead of overwriting someone else's work.
/// </summary>
public static class Siman
{
    /// <summary>
    /// Hex characters kept. Eight is enough to catch the case this exists for — a file that moved
    /// under the agent between its read and its write — while staying short enough that a model
    /// reliably quotes it back. It is a staleness check, not a security boundary.
    /// </summary>
    public const int Length = 8;

    public static string Of(string content)
    {
        ArgumentNullException.ThrowIfNull(content);

        var digest = SHA256.HashData(Encoding.UTF8.GetBytes(content));
        return Convert.ToHexStringLower(digest)[..Length];
    }

    /// <summary>
    /// True when <paramref name="claimed"/> is the mark of <paramref name="content"/>. A blank
    /// claim never matches: the agent has to prove it read the file, and "I didn't look" is not
    /// proof. Comparison ignores case and surrounding space, because models quote marks back
    /// inconsistently and that is not worth failing an edit over.
    /// </summary>
    public static bool Matches(string content, string? claimed) =>
        !string.IsNullOrWhiteSpace(claimed)
        && Of(content).Equals(claimed.Trim(), StringComparison.OrdinalIgnoreCase);
}
