namespace Cherub.Vfs;

/// <summary>
/// The book of remembrance (Hebrew <i>zikaron</i>): what the agent displaced, in the order it did
/// so. Lives in memory for the length of a session and no longer — undo is for taking back the
/// change you just watched happen, not for archiving history that version control keeps better.
/// </summary>
public sealed class ZikaronLedger
{
    /// <summary>
    /// Entries retained before the oldest is dropped. Each holds a whole prior file, so this is
    /// a memory bound as much as a policy: a hundred displaced files is far more than anyone
    /// undoes by hand, and the ones past it are the ones git is for.
    /// </summary>
    public const int DefaultCapacity = 100;

    private readonly Lock _gate = new();
    private readonly Queue<ZikaronEntry> _entries = new();
    private readonly int _capacity;

    private int _next = 1;

    public ZikaronLedger(int capacity = DefaultCapacity)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);
        _capacity = capacity;
    }

    /// <summary>Everything still remembered, oldest first.</summary>
    public IReadOnlyList<ZikaronEntry> Entries
    {
        get
        {
            lock (_gate)
            {
                return [.. _entries];
            }
        }
    }

    /// <summary>Remembers what a change is about to displace, and numbers it.</summary>
    public ZikaronEntry Record(string path, string? before, bool existed)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        lock (_gate)
        {
            // Numbers keep climbing past dropped entries. Reusing them would make an undo issued
            // from a stale listing revert something the operator never saw.
            var entry = new ZikaronEntry(_next++, path, before, existed, DateTimeOffset.UtcNow);
            _entries.Enqueue(entry);

            if (_entries.Count > _capacity)
            {
                _entries.Dequeue();
            }

            return entry;
        }
    }

    /// <summary>The entry with this number, or null if it never existed or has been dropped.</summary>
    public ZikaronEntry? Find(int number)
    {
        lock (_gate)
        {
            foreach (var entry in _entries)
            {
                if (entry.Number == number)
                {
                    return entry;
                }
            }

            return null;
        }
    }

    /// <summary>The most recent entry, or null when nothing has been changed yet.</summary>
    public ZikaronEntry? Last()
    {
        lock (_gate)
        {
            return _entries.Count == 0 ? null : _entries.Last();
        }
    }
}
