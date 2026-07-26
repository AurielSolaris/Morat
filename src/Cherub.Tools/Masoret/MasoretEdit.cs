namespace Cherub.Tools.Masoret;

/// <summary>One anchored replacement.</summary>
/// <param name="Path">Virtual path of the file being edited.</param>
/// <param name="Siman">The revision mark the agent read the file at.</param>
/// <param name="Expect">The exact text to find. Must be unique unless <paramref name="All"/>.</param>
/// <param name="Replacement">What takes its place. Empty deletes the anchor.</param>
/// <param name="All">Replace every occurrence rather than failing on an ambiguous anchor.</param>
public sealed record MasoretEdit(
    string Path,
    string Siman,
    string Expect,
    string Replacement,
    bool All = false);
