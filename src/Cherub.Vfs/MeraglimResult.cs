namespace Cherub.Vfs;

/// <summary>
/// What a search found and whether it saw everything. <paramref name="Truncated"/> is the part
/// that matters: a caller that cannot tell a complete answer from a capped one will report the
/// first two hundred matches as though they were all of them.
/// </summary>
public sealed record MeraglimResult<T>(IReadOnlyList<T> Items, bool Truncated, int FilesScanned);
