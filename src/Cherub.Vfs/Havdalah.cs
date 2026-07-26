using System.Text;

namespace Cherub.Vfs;

/// <summary>
/// Tells one version of a file from another (Hebrew <i>havdalah</i>, separation — the verb used
/// when the light was divided from the darkness). Produces unified-diff hunks so a staged change
/// can be reviewed as the few regions that differ rather than as two whole files.
/// </summary>
public static class Havdalah
{
    /// <summary>Unchanged lines shown either side of a change.</summary>
    public const int Context = 3;

    /// <summary>
    /// Largest changed region, per side, that gets a line-by-line comparison. Past this the diff
    /// degrades to "this block became that block" — the comparison is quadratic, and nobody reads
    /// a two-thousand-line diff line by line anyway.
    /// </summary>
    public const int MaxCompared = 1200;

    public static IReadOnlyList<DiffHunk> Between(string before, string after)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);

        var a = Lines(before);
        var b = Lines(after);

        // Trim what both sides agree on. In the ordinary case — a few lines changed in a large
        // file — this is what keeps the comparison below cheap.
        var head = CommonPrefix(a, b);
        var tail = CommonSuffix(a, b, head);

        var aMiddle = a[head..(a.Length - tail)];
        var bMiddle = b[head..(b.Length - tail)];

        if (aMiddle.Length == 0 && bMiddle.Length == 0)
        {
            return [];
        }

        var steps = new List<Step>();
        for (var i = Math.Max(0, head - Context); i < head; i++)
        {
            steps.Add(new Step(DiffMark.Context, a[i], i + 1, i + 1));
        }

        AppendMiddle(steps, aMiddle, bMiddle, head);

        for (var i = 0; i < Math.Min(Context, tail); i++)
        {
            steps.Add(new Step(DiffMark.Context, a[a.Length - tail + i], a.Length - tail + i + 1, b.Length - tail + i + 1));
        }

        return Group(steps);
    }

    /// <summary>Renders hunks in the unified format every diff reader already knows.</summary>
    public static string Render(IReadOnlyList<DiffHunk> hunks)
    {
        var text = new StringBuilder();

        foreach (var hunk in hunks)
        {
            text.AppendLine(hunk.Header);
            foreach (var line in hunk.Lines)
            {
                text.Append(line.Mark switch
                {
                    DiffMark.Added => '+',
                    DiffMark.Removed => '-',
                    _ => ' ',
                }).AppendLine(line.Text);
            }
        }

        return text.ToString().TrimEnd();
    }

    private static void AppendMiddle(List<Step> steps, string[] a, string[] b, int offset)
    {
        if (a.Length > MaxCompared || b.Length > MaxCompared)
        {
            Emit(steps, a, DiffMark.Removed, offset, offset);
            Emit(steps, b, DiffMark.Added, offset, offset);
            return;
        }

        // Longest common subsequence, computed backwards so the walk below runs forwards and the
        // resulting script is already in file order.
        var table = new int[a.Length + 1, b.Length + 1];
        for (var i = a.Length - 1; i >= 0; i--)
        {
            for (var j = b.Length - 1; j >= 0; j--)
            {
                table[i, j] = a[i] == b[j]
                    ? table[i + 1, j + 1] + 1
                    : Math.Max(table[i + 1, j], table[i, j + 1]);
            }
        }

        int x = 0, y = 0;
        while (x < a.Length && y < b.Length)
        {
            if (a[x] == b[y])
            {
                steps.Add(new Step(DiffMark.Context, a[x], offset + x + 1, offset + y + 1));
                x++;
                y++;
            }
            else if (table[x + 1, y] >= table[x, y + 1])
            {
                steps.Add(new Step(DiffMark.Removed, a[x], offset + x + 1, 0));
                x++;
            }
            else
            {
                steps.Add(new Step(DiffMark.Added, b[y], 0, offset + y + 1));
                y++;
            }
        }

        Emit(steps, a[x..], DiffMark.Removed, offset + x, 0);
        Emit(steps, b[y..], DiffMark.Added, 0, offset + y);
    }

    private static void Emit(List<Step> steps, string[] lines, DiffMark mark, int beforeAt, int afterAt)
    {
        for (var i = 0; i < lines.Length; i++)
        {
            steps.Add(mark == DiffMark.Removed
                ? new Step(mark, lines[i], beforeAt + i + 1, 0)
                : new Step(mark, lines[i], 0, afterAt + i + 1));
        }
    }

    /// <summary>
    /// Splits the script into hunks. Changes closer together than twice the context share a hunk,
    /// because two hunks whose context would overlap read worse than one.
    /// </summary>
    private static List<DiffHunk> Group(List<Step> steps)
    {
        var hunks = new List<DiffHunk>();
        var at = 0;

        while (at < steps.Count)
        {
            while (at < steps.Count && steps[at].Mark == DiffMark.Context)
            {
                at++;
            }

            if (at == steps.Count)
            {
                break;
            }

            var start = Math.Max(0, at - Context);
            var end = at;

            while (end < steps.Count)
            {
                var next = NextChange(steps, end + 1);
                if (next < 0 || next - end > (Context * 2))
                {
                    break;
                }

                end = next;
            }

            end = Math.Min(steps.Count - 1, end + Context);
            hunks.Add(Build(steps, start, end));
            at = end + 1;
        }

        return hunks;
    }

    private static int NextChange(List<Step> steps, int from)
    {
        for (var i = from; i < steps.Count; i++)
        {
            if (steps[i].Mark != DiffMark.Context)
            {
                return i;
            }
        }

        return -1;
    }

    private static DiffHunk Build(List<Step> steps, int start, int end)
    {
        var lines = new List<DiffLine>(end - start + 1);
        var beforeStart = 0;
        var afterStart = 0;

        for (var i = start; i <= end; i++)
        {
            var step = steps[i];
            beforeStart = beforeStart == 0 ? step.Before : beforeStart;
            afterStart = afterStart == 0 ? step.After : afterStart;
            lines.Add(new DiffLine(step.Mark, step.Text, step.Mark == DiffMark.Removed ? step.Before : step.After));
        }

        return new DiffHunk(Math.Max(beforeStart, 1), Math.Max(afterStart, 1), lines);
    }

    private static string[] Lines(string text) =>
        text.Length == 0 ? [] : text.ReplaceLineEndings("\n").Split('\n');

    private static int CommonPrefix(string[] a, string[] b)
    {
        var limit = Math.Min(a.Length, b.Length);
        var i = 0;
        while (i < limit && a[i] == b[i])
        {
            i++;
        }

        return i;
    }

    private static int CommonSuffix(string[] a, string[] b, int head)
    {
        var limit = Math.Min(a.Length, b.Length) - head;
        var i = 0;
        while (i < limit && a[a.Length - 1 - i] == b[b.Length - 1 - i])
        {
            i++;
        }

        return i;
    }

    private readonly record struct Step(DiffMark Mark, string Text, int Before, int After);
}
