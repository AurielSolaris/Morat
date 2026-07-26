using System.Text;

namespace Cherub.Tools.Masoret;

/// <summary>
/// Renders a pending change as the few lines an operator can actually read before approving it.
/// Deliberately not a full diff: the watchman's prompt is a decision, not a review, and a screen
/// of context is how consent prompts come to be approved unread.
/// </summary>
public static class MasoretPreview
{
    /// <summary>Lines shown before the preview is truncated.</summary>
    public const int MaxLines = 24;

    /// <summary>An anchored edit, as the lines it removes followed by the lines it adds.</summary>
    public static string Of(MasoretEdit edit)
    {
        ArgumentNullException.ThrowIfNull(edit);

        return Render(
            Lines(edit.Expect),
            Lines(edit.Replacement),
            edit.All ? "(every occurrence in the file)" : null);
    }

    /// <summary>A whole-file write, which has no anchor and replaces everything already there.</summary>
    public static string OfWrite(string content)
    {
        ArgumentNullException.ThrowIfNull(content);

        return Render([], Lines(content), $"({content.Length} characters, replacing the whole file)");
    }

    private static string Render(string[] removed, string[] added, string? note)
    {
        var body = new StringBuilder();
        var shown = 0;

        foreach (var line in removed)
        {
            if (shown++ >= MaxLines)
            {
                break;
            }

            body.Append("- ").AppendLine(line);
        }

        foreach (var line in added)
        {
            if (shown++ >= MaxLines)
            {
                break;
            }

            body.Append("+ ").AppendLine(line);
        }

        var total = removed.Length + added.Length;
        if (total > MaxLines)
        {
            body.Append("… ").Append(total - MaxLines).AppendLine(" more lines");
        }

        if (note is not null)
        {
            body.AppendLine(note);
        }

        return body.ToString().TrimEnd();
    }

    private static string[] Lines(string value) =>
        value.Length == 0 ? [] : value.ReplaceLineEndings("\n").Split('\n');
}
