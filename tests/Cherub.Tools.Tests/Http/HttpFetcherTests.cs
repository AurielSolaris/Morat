using System.Net;
using System.Text;
using Cherub.Tools.Http;

namespace Cherub.Tools.Tests.Http;

public class HttpFetcherTests
{
    // AllowPrivateNetwork short-circuits DNS, so these tests never touch the network.
    private static readonly HttpFetchOptions Local = new() { AllowPrivateNetwork = true };

    private static HttpFetcher Fetcher(StubHandler handler, HttpFetchOptions? options = null) =>
        new(options ?? Local, new HttpClient(handler));

    [Fact]
    public async Task Returns_status_body_and_content_type()
    {
        using var fetcher = Fetcher(StubHandler.Text("""{"ok":true}""", contentType: "application/json"));

        var response = await fetcher.FetchAsync(new HttpFetchRequest("https://example.com/api"));

        Assert.Equal(200, response.StatusCode);
        Assert.True(response.IsSuccess);
        Assert.Equal("""{"ok":true}""", response.Body);
        Assert.Contains("application/json", response.ContentType);
        Assert.False(response.Truncated);
    }

    [Fact]
    public async Task Sends_the_configured_user_agent()
    {
        var handler = StubHandler.Text("hi");
        using var fetcher = Fetcher(handler, Local with { UserAgent = "Cherub/test" });

        await fetcher.FetchAsync(new HttpFetchRequest("https://example.com/"));

        Assert.Equal("Cherub/test", handler.Requests[0].Headers.UserAgent.ToString());
    }

    [Fact]
    public async Task Truncates_a_body_that_exceeds_the_cap()
    {
        using var fetcher = Fetcher(StubHandler.Text(new string('x', 5_000)), Local with { MaxResponseBytes = 100 });

        var response = await fetcher.FetchAsync(new HttpFetchRequest("https://example.com/big"));

        Assert.True(response.Truncated);
        Assert.Equal(100, response.Body.Length);
        Assert.Equal(5_000, response.ByteCount);
    }

    [Fact]
    public async Task Does_not_decode_binary_content_as_text()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent([0x89, 0x50, 0x4E, 0x47]) { Headers = { ContentType = new("image/png") } },
        });
        using var fetcher = Fetcher(handler);

        var response = await fetcher.FetchAsync(new HttpFetchRequest("https://example.com/logo.png"));

        Assert.Contains("not decoded as text", response.Body);
    }

    [Fact]
    public async Task Follows_a_redirect_and_reports_the_final_url()
    {
        var handler = new StubHandler(request => request.RequestUri!.AbsolutePath == "/start"
            ? new HttpResponseMessage(HttpStatusCode.Moved) { Headers = { Location = new Uri("https://example.com/end") } }
            : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("arrived") });
        using var fetcher = Fetcher(handler);

        var response = await fetcher.FetchAsync(new HttpFetchRequest("https://example.com/start"));

        Assert.Equal("arrived", response.Body);
        Assert.Equal("https://example.com/end", response.FinalUrl);
    }

    [Fact]
    public async Task Stops_after_the_redirect_limit()
    {
        var handler = new StubHandler(request => new HttpResponseMessage(HttpStatusCode.Redirect)
        {
            Headers = { Location = new Uri($"https://example.com/{Guid.NewGuid()}") },
        });
        using var fetcher = Fetcher(handler, Local with { MaxRedirects = 2 });

        var ex = await Assert.ThrowsAsync<HttpFetchException>(
            () => fetcher.FetchAsync(new HttpFetchRequest("https://example.com/loop")));

        Assert.Contains("redirects", ex.Message);
    }

    [Fact]
    public async Task Sends_a_body_for_a_post()
    {
        var handler = StubHandler.Text("created", HttpStatusCode.Created);
        using var fetcher = Fetcher(handler);

        var response = await fetcher.FetchAsync(
            new HttpFetchRequest("https://example.com/items", "POST", Body: """{"name":"x"}"""));

        Assert.Equal(201, response.StatusCode);
        Assert.Equal(HttpMethod.Post, handler.Requests[0].Method);
        Assert.Equal("""{"name":"x"}""", handler.Bodies[0]);
    }

    [Fact]
    public async Task Honours_the_declared_charset()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("héllo", Encoding.Latin1, "text/plain"),
        });
        using var fetcher = Fetcher(handler);

        var response = await fetcher.FetchAsync(new HttpFetchRequest("https://example.com/"));

        Assert.Equal("héllo", response.Body);
    }

    [Fact]
    public async Task Refuses_a_private_target_by_default()
    {
        using var fetcher = new HttpFetcher(new HttpFetchOptions(), new HttpClient(StubHandler.Text("secret")));

        await Assert.ThrowsAsync<HttpFetchException>(
            () => fetcher.FetchAsync(new HttpFetchRequest("http://169.254.169.254/latest/meta-data/")));
    }
}
