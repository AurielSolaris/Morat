namespace Cherub.Vfs;

/// <summary>
/// The pending set: every file the agent has changed in the working copy but not yet in the
/// project. Holding it in memory is deliberate — an unaccepted change is a proposal, and a
/// proposal that outlives the conversation that produced it is just a stale file on disk.
/// </summary>
public sealed class DemutStage
{
    private readonly Lock _gate = new();
    private readonly Dictionary<string, DemutEntry> _entries = new(StringComparer.Ordinal);

    public bool IsEmpty
    {
        get
        {
            lock (_gate)
            {
                return _entries.Count == 0;
            }
        }
    }

    public int Count
    {
        get
        {
            lock (_gate)
            {
                return _entries.Count;
            }
        }
    }

    /// <summary>Pending changes, ordered by path so a review reads the same way twice.</summary>
    public IReadOnlyList<DemutEntry> Entries
    {
        get
        {
            lock (_gate)
            {
                var entries = new List<DemutEntry>(_entries.Values);
                entries.Sort((x, y) => string.CompareOrdinal(x.Path, y.Path));
                return entries;
            }
        }
    }

    public DemutEntry? Find(string path)
    {
        lock (_gate)
        {
            return _entries.GetValueOrDefault(path);
        }
    }

    /// <summary>
    /// Records the agent's version of a file. <paramref name="original"/> and
    /// <paramref name="existed"/> describe the real file and are only believed the first time a
    /// path is staged: the second write to a file must still diff against what was there before
    /// the first, not against the agent's own previous draft.
    /// </summary>
    /// <returns>The entry now held, or null when the change cancelled out and was dropped.</returns>
    public DemutEntry? Put(string path, string? staged, string? original, bool existed)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        lock (_gate)
        {
            if (_entries.TryGetValue(path, out var prior))
            {
                original = prior.Original;
                existed = prior.Existed;
            }

            var entry = new DemutEntry(path, staged, original, existed);
            if (entry.HasEffect)
            {
                _entries[path] = entry;
                return entry;
            }

            _entries.Remove(path);
            return null;
        }
    }

    /// <summary>Forgets one pending change. False when there was nothing staged for that path.</summary>
    public bool Drop(string path)
    {
        lock (_gate)
        {
            return _entries.Remove(path);
        }
    }

    /// <summary>Forgets everything pending, and reports how much was discarded.</summary>
    public int Clear()
    {
        lock (_gate)
        {
            var count = _entries.Count;
            _entries.Clear();
            return count;
        }
    }
}
