namespace Cherub.Tui.Tests;

/// <summary>Scripts a working copy and records what the shell asked of it.</summary>
internal sealed class RecordingWorkspaceDraft : IWorkspaceDraft
{
    public List<DraftChange> Changes { get; } = [];

    /// <summary>Paths passed to each command; null means "everything".</summary>
    public List<string?> Diffed { get; } = [];

    public List<string?> Accepted { get; } = [];

    public List<string?> Rejected { get; } = [];

    /// <summary>Files reported as changed underneath the agent.</summary>
    public IReadOnlyList<string> Conflicts { get; init; } = [];

    /// <summary>Thrown instead of applying, for the failure path.</summary>
    public Exception? OnAccept { get; init; }

    public IReadOnlyList<DraftChange> Pending() => Changes;

    public string Diff(string? path)
    {
        Diffed.Add(path);

        if (path is null)
        {
            return string.Join('\n', Changes.Select(c => $"{c.Description}\n+staged"));
        }

        var one = Changes.FirstOrDefault(c => c.Path == path);
        return one is null ? string.Empty : $"{one.Description}\n+staged";
    }

    public Task<DraftOutcome> AcceptAsync(string? path, CancellationToken cancellationToken = default)
    {
        Accepted.Add(path);

        if (OnAccept is not null)
        {
            throw OnAccept;
        }

        var applied = Changes
            .Where(c => path is null || c.Path == path)
            .Select(c => c.Path)
            .Where(p => !Conflicts.Contains(p))
            .ToList();

        return Task.FromResult(new DraftOutcome(applied, [.. Conflicts]));
    }

    public int Reject(string? path)
    {
        Rejected.Add(path);

        var dropped = Changes.RemoveAll(c => path is null || c.Path == path);
        return dropped;
    }
}
