namespace Cherub.Tools.Masoret;

/// <summary>
/// The outcome of an applied edit. <paramref name="Siman"/> is the file's new mark, handed back
/// so a second edit to the same file can be anchored without spending another read on it.
/// </summary>
public sealed record MasoretResult(string Content, int Replacements, string Siman);
