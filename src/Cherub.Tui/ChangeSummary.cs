namespace Cherub.Tui;

/// <summary>One entry in the shell's view of what the agent has changed this session.</summary>
public sealed record ChangeSummary(int Number, string Description, DateTimeOffset At);
