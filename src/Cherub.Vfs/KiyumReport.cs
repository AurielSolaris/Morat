namespace Cherub.Vfs;

/// <summary>
/// What happened when staged changes were pushed to the real project. Anything in
/// <paramref name="Conflicted"/> was left staged and untouched on disk, so it can be reviewed
/// again against what the file now says.
/// </summary>
public sealed record KiyumReport(IReadOnlyList<string> Applied, IReadOnlyList<string> Conflicted)
{
    public static readonly KiyumReport Nothing = new([], []);

    public bool IsEmpty => Applied.Count == 0 && Conflicted.Count == 0;
}
