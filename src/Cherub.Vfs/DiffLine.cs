namespace Cherub.Vfs;

/// <summary>
/// One line of a rendered diff. <paramref name="Number"/> is the 1-based line number on the side
/// the line belongs to — the before file for a removal, the after file for an addition or a
/// context line.
/// </summary>
public sealed record DiffLine(DiffMark Mark, string Text, int Number);
