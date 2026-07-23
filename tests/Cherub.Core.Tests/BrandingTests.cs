using Cherub.Core;

namespace Cherub.Core.Tests;

public class BrandingTests
{
    [Fact]
    public void Product_is_morat_and_release_is_angel()
    {
        Assert.Equal("Morat", Branding.Product);
        Assert.Equal("angel", Branding.ReleaseCodename);
        Assert.Equal("Cherub", Branding.Cherub);
    }

    [Fact]
    public void Version_line_reads_product_version_codename()
    {
        Assert.Equal($"Morat {Branding.Version} “angel”", Branding.VersionLine);
    }
}
