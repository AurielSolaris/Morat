namespace Cherub.Core;

/// <summary>
/// The product's names, in one place. <see cref="Product"/> is what users see; <see cref="Cherub"/>
/// names the guardian system inside it — the VFS and the web handler that keep file and network
/// access safe. <see cref="ReleaseCodename"/> follows an angelic naming scheme and marks the
/// pre-release line (v0.1–v1.0).
/// </summary>
public static class Branding
{
    /// <summary>The user-facing product name.</summary>
    public const string Product = "Morat";

    /// <summary>The guardian subsystem: the VFS (path privacy) and the web handler (URL/SSRF guard).</summary>
    public const string Cherub = "Cherub";

    /// <summary>Pre-release codename for the v0.1–v1.0 line.</summary>
    public const string ReleaseCodename = "angel";

    public const string Version = "0.2.0";

    /// <summary>e.g. <c>Morat 0.2.0 “angel”</c>, for banners and about-text.</summary>
    public static string VersionLine => $"{Product} {Version} “{ReleaseCodename}”";
}
