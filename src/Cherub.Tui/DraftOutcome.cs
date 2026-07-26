namespace Cherub.Tui;

/// <summary>
/// What accepting did. <paramref name="Conflicted"/> holds files the real project changed under
/// the agent — nothing was written to those, and they are still staged.
/// </summary>
public sealed record DraftOutcome(IReadOnlyList<string> Applied, IReadOnlyList<string> Conflicted);
