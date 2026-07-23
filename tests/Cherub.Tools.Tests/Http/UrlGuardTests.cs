using System.Net;
using Cherub.Tools.Http;

namespace Cherub.Tools.Tests.Http;

public class UrlGuardTests
{
    private static readonly HttpFetchOptions Default = new();

    [Fact]
    public void Accepts_an_absolute_https_url()
    {
        var uri = UrlGuard.Parse("https://example.com/page", Default);

        Assert.Equal("example.com", uri.Host);
    }

    [Theory]
    [InlineData("not a url")]
    [InlineData("/relative/path")]
    public void Rejects_a_non_absolute_url(string url)
    {
        Assert.Throws<HttpFetchException>(() => UrlGuard.Parse(url, Default));
    }

    [Theory]
    [InlineData("file:///C:/windows/win.ini")]
    [InlineData("ftp://example.com/x")]
    public void Rejects_a_disallowed_scheme(string url)
    {
        var ex = Assert.Throws<HttpFetchException>(() => UrlGuard.Parse(url, Default));
        Assert.Contains("Scheme", ex.Message);
    }

    [Fact]
    public void Enforces_the_host_allow_list()
    {
        var options = Default with { AllowedHosts = ["example.com"] };

        Assert.Equal("example.com", UrlGuard.Parse("https://example.com/a", options).Host);
        Assert.Throws<HttpFetchException>(() => UrlGuard.Parse("https://elsewhere.com/a", options));
    }

    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("10.0.0.5")]
    [InlineData("172.16.4.1")]
    [InlineData("192.168.1.1")]
    [InlineData("169.254.169.254")]  // cloud metadata endpoint
    [InlineData("100.64.0.1")]
    [InlineData("0.0.0.0")]
    [InlineData("::1")]
    [InlineData("fe80::1")]
    [InlineData("fd00::1")]
    public void Recognises_private_addresses(string address)
    {
        Assert.True(UrlGuard.IsPrivate(IPAddress.Parse(address)));
    }

    [Theory]
    [InlineData("8.8.8.8")]
    [InlineData("93.184.216.34")]
    [InlineData("2606:2800:220:1:248:1893:25c8:1946")]
    public void Recognises_public_addresses(string address)
    {
        Assert.False(UrlGuard.IsPrivate(IPAddress.Parse(address)));
    }

    [Fact]
    public async Task Blocks_a_literal_private_target()
    {
        var uri = new Uri("http://169.254.169.254/latest/meta-data/");

        var ex = await Assert.ThrowsAsync<HttpFetchException>(
            () => UrlGuard.EnsureRoutableAsync(uri, Default));

        Assert.Contains("private address", ex.Message);
    }

    [Fact]
    public async Task Allows_a_private_target_when_opted_in()
    {
        var options = Default with { AllowPrivateNetwork = true };

        await UrlGuard.EnsureRoutableAsync(new Uri("http://127.0.0.1:8080/"), options);
    }
}
