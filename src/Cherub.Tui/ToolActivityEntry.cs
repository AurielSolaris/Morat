namespace Cherub.Tui;

/// <summary>One tool call from a turn, as the shell reports it.</summary>
public sealed record ToolActivityEntry(string Name, bool Failed, string Detail);
