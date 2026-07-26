namespace Cherub.Tui.Tests;

/// <summary>Scripts undo results and records what the shell asked for.</summary>
internal sealed class RecordingChangeLedger : IChangeLedger
{
    public List<ChangeSummary> Changes { get; } = [];

    /// <summary>Numbers passed to <see cref="UndoAsync"/>; null means "the most recent".</summary>
    public List<int?> Undone { get; } = [];

    /// <summary>Thrown instead of undoing, for the failure path.</summary>
    public Exception? OnUndo { get; init; }

    public IReadOnlyList<ChangeSummary> List() => Changes;

    public Task<ChangeSummary?> UndoAsync(int? number, CancellationToken cancellationToken = default)
    {
        Undone.Add(number);

        if (OnUndo is not null)
        {
            throw OnUndo;
        }

        var found = number is null
            ? Changes.LastOrDefault()
            : Changes.FirstOrDefault(c => c.Number == number);

        return Task.FromResult(found);
    }
}
