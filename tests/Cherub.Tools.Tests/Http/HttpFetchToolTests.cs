using Cherub.Core.Conversation;
using Cherub.Tools.Http;

namespace Cherub.Tools.Tests.Http;

public class HttpFetchToolTests
{
    private sealed class StubFetcher : IHttpFetcher
    {
        private readonly Func<HttpFetchRequest, HttpFetchResponse> _respond;

        public StubFetcher(Func<HttpFetchRequest, HttpFetchResponse> respond) => _respond = respond;

        public HttpFetchRequest? Last { get; private set; }

        public Task<HttpFetchResponse> FetchAsync(HttpFetchRequest request, CancellationToken cancellationToken = default)
        {
            Last = request;
            return Task.FromResult(_respond(request));
        }
    }

    private static HttpFetchResponse Ok(string body = "hello") =>
        new(200, "https://example.com/", "text/plain", body, false, body.Length);

    [Fact]
    public void Declares_url_as_the_only_required_argument()
    {
        var tool = new HttpFetchTool(new StubFetcher(_ => Ok()));

        Assert.Equal("http_fetch", tool.Schema.Name);
        Assert.Equal(["url"], tool.Schema.Required);
        Assert.Contains("curl", tool.Schema.Description);
    }

    [Fact]
    public async Task Fetches_the_requested_url()
    {
        var fetcher = new StubFetcher(_ => Ok("page body"));
        var tool = new HttpFetchTool(fetcher);

        var outcome = await tool.InvokeAsync(
            ToolInvocation.FromJson("c1", "http_fetch", """{"url":"https://example.com/"}"""));

        Assert.False(outcome.IsError);
        Assert.Equal("https://example.com/", fetcher.Last!.Url);
        Assert.Equal("GET", fetcher.Last.Method);
        Assert.Contains("HTTP 200", outcome.Content);
        Assert.Contains("page body", outcome.Content);
    }

    [Fact]
    public async Task Passes_method_body_and_headers_through()
    {
        var fetcher = new StubFetcher(_ => Ok());
        var tool = new HttpFetchTool(fetcher);

        await tool.InvokeAsync(ToolInvocation.FromJson("c1", "http_fetch", """
            {
              "url": "https://example.com/items",
              "method": "POST",
              "body": "{\"a\":1}",
              "content_type": "application/json",
              "headers": { "X-Trace": "abc" }
            }
            """));

        Assert.Equal("POST", fetcher.Last!.Method);
        Assert.Equal("""{"a":1}""", fetcher.Last.Body);
        Assert.Equal("application/json", fetcher.Last.ContentType);
        Assert.Equal("abc", fetcher.Last.Headers!["X-Trace"]);
    }

    [Fact]
    public async Task Reports_a_missing_url_as_a_tool_error()
    {
        var tool = new HttpFetchTool(new StubFetcher(_ => Ok()));

        var outcome = await tool.InvokeAsync(ToolInvocation.FromJson("c1", "http_fetch", "{}"));

        Assert.True(outcome.IsError);
        Assert.Contains("url", outcome.Content);
    }

    [Fact]
    public async Task Turns_a_policy_rejection_into_a_tool_error()
    {
        var tool = new HttpFetchTool(new StubFetcher(_ => throw new HttpFetchException("blocked by policy")));

        var outcome = await tool.InvokeAsync(
            ToolInvocation.FromJson("c1", "http_fetch", """{"url":"http://127.0.0.1/"}"""));

        Assert.True(outcome.IsError);
        Assert.Equal("blocked by policy", outcome.Content);
    }

    [Fact]
    public async Task Flags_a_truncated_body()
    {
        var tool = new HttpFetchTool(new StubFetcher(
            _ => new HttpFetchResponse(200, "https://example.com/", "text/html", "start", true, 9_000)));

        var outcome = await tool.InvokeAsync(
            ToolInvocation.FromJson("c1", "http_fetch", """{"url":"https://example.com/"}"""));

        Assert.Contains("truncated", outcome.Content);
        Assert.Contains("9000", outcome.Content);
    }
}
