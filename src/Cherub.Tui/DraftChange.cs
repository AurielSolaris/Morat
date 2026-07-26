namespace Cherub.Tui;

/// <summary>One pending change in the working copy, as the shell lists it.</summary>
public sealed record DraftChange(string Path, string Description, int Added, int Removed);
