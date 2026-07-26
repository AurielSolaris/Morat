using System.Text;

namespace Cherub.Vfs;

/// <summary>
/// Making the working copy stand (Hebrew <i>kiyum</i>, fulfilment — bringing something into
/// effect). Renders the pending set for review, and pushes it to the real project once someone
/// has said yes.
/// </summary>
public static class Kiyum
{
    /// <summary>
    /// The diff a user reads before accepting: every pending change, or just one path's worth.
    /// Needs no IO — both sides of every diff are already held in the stage.
    /// </summary>
    public static string Review(DemutFileSystem files, string? path = null)
    {
        ArgumentNullException.ThrowIfNull(files);

        var review = new StringBuilder();

        foreach (var entry in Selected(files, path))
        {
            if (entry.Existed && entry.Original is null)
            {
                review.Append(entry.Summary)
                    .AppendLine("  (too large to read, so it cannot be shown or accepted)")
                    .AppendLine();
                continue;
            }

            var hunks = Havdalah.Between(entry.Original ?? string.Empty, entry.Staged ?? string.Empty);
            var added = hunks.Sum(h => h.Added);
            var removed = hunks.Sum(h => h.Removed);

            review.Append(entry.Summary).Append("  (+").Append(added).Append(" -").Append(removed).AppendLine(")");
            review.AppendLine(Havdalah.Render(hunks)).AppendLine();
        }

        return review.ToString().TrimEnd();
    }

    /// <summary>
    /// Writes the pending set through to the real project, dropping each change from the stage as
    /// it lands. A change whose file has moved on since it was staged is <em>not</em> applied: it
    /// is reported and left staged, because overwriting it would destroy an edit nobody reviewed.
    ///
    /// Applies file by file, so a failure part-way leaves the earlier files applied and the rest
    /// staged rather than rolling back — the point is to keep what already succeeded.
    /// </summary>
    public static async Task<KiyumReport> ApplyAsync(
        DemutFileSystem files,
        string? path = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(files);

        var applied = new List<string>();
        var conflicted = new List<string>();

        foreach (var entry in Selected(files, path))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!entry.StillMatches(await RealTextAsync(files, entry.Path, cancellationToken)))
            {
                conflicted.Add(entry.Path);
                continue;
            }

            if (entry.Staged is null)
            {
                await files.Project.DeleteAsync(entry.Path, cancellationToken);
            }
            else
            {
                await files.Project.WriteTextAsync(entry.Path, entry.Staged, cancellationToken);
            }

            files.Stage.Drop(entry.Path);
            applied.Add(entry.Path);
        }

        return new KiyumReport(applied, conflicted);
    }

    private static IReadOnlyList<DemutEntry> Selected(DemutFileSystem files, string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return files.Stage.Entries;
        }

        var one = files.Stage.Find(VirtualPath.Parse(path).Canonical);
        return one is null ? [] : [one];
    }

    /// <summary>The real file now, or null when it is absent or cannot be read.</summary>
    private static async Task<string?> RealTextAsync(
        DemutFileSystem files,
        string path,
        CancellationToken cancellationToken)
    {
        try
        {
            return await files.Project.ExistsAsync(path, cancellationToken)
                ? await files.Project.ReadTextAsync(path, cancellationToken)
                : null;
        }
        catch (VfsException)
        {
            // Unreadable now. Treated as "not what we staged against", which routes it to the
            // conflict list instead of a blind overwrite.
            return null;
        }
    }
}
