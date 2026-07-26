namespace Cherub.Tools.Masoret;

/// <summary>
/// Applies a <see cref="MasoretEdit"/> to file text. Pure — no IO, no paths — so the rules about
/// what makes an edit safe are testable on their own.
///
/// Three things get an edit refused: a stale <see cref="Siman"/> (the file changed since the
/// agent read it), an anchor that is not there (the agent is editing text it imagined), and an
/// anchor that appears more than once (the agent does not know which one it means). All three are
/// cases where a model that rewrites whole files would silently destroy work instead.
/// </summary>
public static class MasoretPatch
{
    public static MasoretResult Apply(string content, MasoretEdit edit)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(edit);

        if (string.IsNullOrEmpty(edit.Expect))
        {
            throw new MasoretException(
                "'expect' must not be empty — it is the text being replaced. To create a file or "
                + "replace it wholesale, use fs_write.");
        }

        if (!Siman.Matches(content, edit.Siman))
        {
            throw new MasoretException(
                $"'{edit.Path}' is at siman {Siman.Of(content)}, not '{edit.Siman?.Trim()}'. It changed "
                + "since you read it. Read it again and re-anchor the edit against what is there now.");
        }

        var (expect, replacement) = Reconcile(content, edit);
        var count = Occurrences(content, expect);

        if (count == 0)
        {
            throw new MasoretException(
                $"The 'expect' text does not appear in '{edit.Path}'. Quote it exactly as fs_read "
                + "returned it, whitespace and all, rather than from memory.");
        }

        if (count > 1 && !edit.All)
        {
            throw new MasoretException(
                $"The 'expect' text appears {count} times in '{edit.Path}', so the edit is ambiguous. "
                + "Include surrounding lines until it is unique, or pass all=true to change every one.");
        }

        var updated = edit.All
            ? content.Replace(expect, replacement, StringComparison.Ordinal)
            : ReplaceFirst(content, expect, replacement);

        return new MasoretResult(updated, edit.All ? count : 1, Siman.Of(updated));
    }

    /// <summary>
    /// Bridges the line-ending mismatch that would otherwise fail perfectly good edits: a model
    /// quotes an anchor back with '\n' while the file on disk is CRLF, so an exact search finds
    /// nothing. Only reached once the literal match has already missed, so a file that genuinely
    /// mixes endings is still matched exactly first.
    /// </summary>
    private static (string Expect, string Replacement) Reconcile(string content, MasoretEdit edit)
    {
        if (Occurrences(content, edit.Expect) > 0 || !content.Contains('\r'))
        {
            return (edit.Expect, edit.Replacement);
        }

        return (ToCrLf(edit.Expect), ToCrLf(edit.Replacement));
    }

    private static string ToCrLf(string value) =>
        value.Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\n", "\r\n", StringComparison.Ordinal);

    private static int Occurrences(string haystack, string needle)
    {
        var count = 0;
        var at = 0;

        while ((at = haystack.IndexOf(needle, at, StringComparison.Ordinal)) >= 0)
        {
            count++;
            at += needle.Length;
        }

        return count;
    }

    private static string ReplaceFirst(string content, string expect, string replacement)
    {
        var at = content.IndexOf(expect, StringComparison.Ordinal);
        return string.Concat(content.AsSpan(0, at), replacement, content.AsSpan(at + expect.Length));
    }
}
