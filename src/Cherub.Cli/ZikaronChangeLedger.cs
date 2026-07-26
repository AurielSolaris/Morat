using Cherub.Tui;
using Cherub.Vfs;

namespace Cherub.Cli;

/// <summary>
/// Adapts <see cref="ZikaronFileSystem"/> to the shell's <see cref="IChangeLedger"/>, which is
/// what keeps <c>/undo</c> in a project that has never heard of a filesystem.
/// </summary>
public sealed class ZikaronChangeLedger : IChangeLedger
{
    private readonly ZikaronFileSystem _files;

    public ZikaronChangeLedger(ZikaronFileSystem files) =>
        _files = files ?? throw new ArgumentNullException(nameof(files));

    public IReadOnlyList<ChangeSummary> List()
    {
        var entries = _files.Ledger.Entries;
        var summaries = new List<ChangeSummary>(entries.Count);

        foreach (var entry in entries)
        {
            summaries.Add(new ChangeSummary(entry.Number, entry.Summary, entry.At));
        }

        return summaries;
    }

    public async Task<ChangeSummary?> UndoAsync(int? number, CancellationToken cancellationToken = default)
    {
        var undone = number is null
            ? await _files.RevertLastAsync(cancellationToken)
            : await _files.RevertAsync(number.Value, cancellationToken);

        return undone is null ? null : new ChangeSummary(undone.Number, undone.Summary, undone.At);
    }
}
