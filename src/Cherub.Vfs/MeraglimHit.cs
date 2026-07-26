namespace Cherub.Vfs;

/// <summary>One matching line found by a search. <paramref name="Line"/> is 1-based.</summary>
public sealed record MeraglimHit(VirtualPath Path, int Line, string Text);
