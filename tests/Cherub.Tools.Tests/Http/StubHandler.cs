using System.Net;

namespace Cherub.Tools.Tests.Http;

/// <summary>Serves canned responses so fetch behaviour can be tested without a network.</summary>
internal sealed class StubHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, HttpResponseMessage> _respond;

    public StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond)
    {
        _respond = respond;
    }

    public List<HttpRequestMessage> Requests { get; } = [];

    /// <summary>Bodies are read here because the fetcher disposes each request message.</summary>
    public List<string?> Bodies { get; } = [];

    public static StubHandler Text(string body, HttpStatusCode status = HttpStatusCode.OK, string contentType = "text/plain")
        => new(_ => new HttpResponseMessage(status) { Content = new StringContent(body, System.Text.Encoding.UTF8, contentType) });

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        Requests.Add(request);
        Bodies.Add(request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken));
        return _respond(request);
    }
}
