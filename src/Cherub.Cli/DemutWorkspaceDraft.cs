using Cherub.Tui;
using Cherub.Vfs;

namespace Cherub.Cli;

/// <summary>
/// Adapts <see cref="DemutFileSystem"/> to the shell's <see cref="IWorkspaceDraft"/>, which is
/// what keeps <c>/diff</c>, <c>/accept</c> and <c>/reject</c> in a project that has never heard
/// of a filesystem.
/// </summary>
public sealed class DemutWorkspaceDraft : IWorkspaceDraft
{
    private readonly DemutFileSystem _files;

    public DemutWorkspaceDraft(DemutFileSystem files) =>
        _files = files ?? throw new ArgumentNullException(nameof(files));

    public IReadOnlyList<DraftChange> Pending()
    {
        var entries = _files.Stage.Entries;
        var changes = new List<DraftChange>(entries.Count);

        foreach (var entry in entries)
        {
            // A file too large to have been snapshotted has no diff to count; its summary is the
            // whole story, and Kiyum explains why it cannot be accepted.
            var countable = !entry.Existed || entry.Original is not null;
            var hunks = countable
                ? Havdalah.Between(entry.Original ?? string.Empty, entry.Staged ?? string.Empty)
                : [];

            changes.Add(new DraftChange(
                entry.Path, entry.Summary, hunks.Sum(h => h.Added), hunks.Sum(h => h.Removed)));
        }

        return changes;
    }

    public string Diff(string? path) => Kiyum.Review(_files, path);

    public async Task<DraftOutcome> AcceptAsync(string? path, CancellationToken cancellationToken = default)
    {
        var report = await Kiyum.ApplyAsync(_files, path, cancellationToken);
        return new DraftOutcome(report.Applied, report.Conflicted);
    }

    public int Reject(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return _files.Stage.Clear();
        }

        return _files.Stage.Drop(VirtualPath.Parse(path).Canonical) ? 1 : 0;
    }
}
