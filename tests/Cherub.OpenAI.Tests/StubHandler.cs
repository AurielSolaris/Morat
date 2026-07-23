using System.Net;
using System.Text;
using System.Text.Json;

namespace Cherub.OpenAI.Tests;

/// <summary>Captures the outgoing request body and replies with a canned payload.</summary>
internal sealed class StubHandler : HttpMessageHandler
{
    private readonly HttpStatusCode _status;
    private readonly string _body;

    public StubHandler(string body, HttpStatusCode status = HttpStatusCode.OK)
    {
        _body = body;
        _status = status;
    }

    public string? CapturedBody { get; private set; }

    public HttpRequestMessage? CapturedRequest { get; private set; }

    public JsonElement CapturedJson => JsonDocument.Parse(CapturedBody!).RootElement;

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        CapturedRequest = request;
        CapturedBody = request.Content is null
            ? null
            : await request.Content.ReadAsStringAsync(cancellationToken);

        return new HttpResponseMessage(_status)
        {
            Content = new StringContent(_body, Encoding.UTF8, "application/json"),
        };
    }

    public static StubHandler Replying(string content) => new($$"""
        { "choices": [ { "message": { "role": "assistant", "content": {{JsonSerializer.Serialize(content)}} }, "finish_reason": "stop" } ] }
        """);
}
