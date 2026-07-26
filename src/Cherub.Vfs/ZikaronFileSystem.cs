namespace Cherub.Vfs;

/// <summary>
/// A filesystem that remembers what it displaced. Wrapping <see cref="IVirtualFileSystem"/> rather
/// than teaching each tool to journal means every write is recorded, including the ones added by
/// tools written later — a tool cannot forget to be undoable.
///
/// An undo is itself a write, so it is journalled too and can be undone in turn.
/// </summary>
public sealed class ZikaronFileSystem : IVirtualFileSystem
{
    private readonly IVirtualFileSystem _inner;

    public ZikaronFileSystem(IVirtualFileSystem inner, ZikaronLedger? ledger = null)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        Ledger = ledger ?? new ZikaronLedger();
    }

    public ZikaronLedger Ledger { get; }

    public Task<string> ReadTextAsync(string virtualPath, CancellationToken cancellationToken = default) =>
        _inner.ReadTextAsync(virtualPath, cancellationToken);

    public Task<IReadOnlyList<VfsEntry>> ListAsync(string virtualPath, CancellationToken cancellationToken = default) =>
        _inner.ListAsync(virtualPath, cancellationToken);

    public Task<bool> ExistsAsync(string virtualPath, CancellationToken cancellationToken = default) =>
        _inner.ExistsAsync(virtualPath, cancellationToken);

    public async Task WriteTextAsync(
        string virtualPath,
        string content,
        CancellationToken cancellationToken = default)
    {
        var (before, existed) = await SnapshotAsync(virtualPath, cancellationToken);
        await _inner.WriteTextAsync(virtualPath, content, cancellationToken);

        // Recorded only after the write succeeds: a failed write displaced nothing, and an entry
        // for it would offer to "undo" a change that never happened.
        Ledger.Record(virtualPath, before, existed);
    }

    public async Task DeleteAsync(string virtualPath, CancellationToken cancellationToken = default)
    {
        var (before, existed) = await SnapshotAsync(virtualPath, cancellationToken);
        await _inner.DeleteAsync(virtualPath, cancellationToken);
        Ledger.Record(virtualPath, before, existed);
    }

    /// <summary>
    /// Puts back what entry <paramref name="number"/> displaced, and returns the entry undone.
    /// Null when there is no such entry; throws <see cref="VfsException"/> when the entry exists
    /// but was never recoverable.
    /// </summary>
    public async Task<ZikaronEntry?> RevertAsync(int number, CancellationToken cancellationToken = default)
    {
        var entry = Ledger.Find(number);
        if (entry is null)
        {
            return null;
        }

        if (!entry.CanRevert)
        {
            throw new VfsException(
                $"Change {number} to '{entry.Path}' was too large to snapshot, so it cannot be undone.");
        }

        if (entry.Existed)
        {
            await WriteTextAsync(entry.Path, entry.Before!, cancellationToken);
        }
        else
        {
            await DeleteAsync(entry.Path, cancellationToken);
        }

        return entry;
    }

    /// <summary>Undoes the most recent change, or returns null when there is nothing to undo.</summary>
    public Task<ZikaronEntry?> RevertLastAsync(CancellationToken cancellationToken = default)
    {
        var last = Ledger.Last();
        return last is null ? Task.FromResult<ZikaronEntry?>(null) : RevertAsync(last.Number, cancellationToken);
    }

    private async Task<(string? Before, bool Existed)> SnapshotAsync(
        string virtualPath,
        CancellationToken cancellationToken)
    {
        if (!await _inner.ExistsAsync(virtualPath, cancellationToken))
        {
            return (null, false);
        }

        try
        {
            return (await _inner.ReadTextAsync(virtualPath, cancellationToken), true);
        }
        catch (VfsException)
        {
            // Over the read cap, or binary, or locked. Record that it existed but was not
            // captured: undo will then refuse rather than delete a file it cannot restore.
            return (null, true);
        }
    }
}
