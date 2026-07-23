using System.Text;
using System.Text.Json;
using Cherub.Core.Abstractions;
using Cherub.Core.Conversation;
using Cherub.Core.Tools;

namespace Cherub.Tools.Http;

/// <summary>Exposes <see cref="IHttpFetcher"/> to the model as the <c>http_fetch</c> tool.</summary>
public sealed class HttpFetchTool : ITool
{
    public const string ToolName = "http_fetch";

    private const string Properties = """
        {
          "url": { "type": "string", "description": "Absolute http:// or https:// URL to retrieve." },
          "method": { "type": "string", "enum": ["GET", "HEAD", "POST", "PUT", "PATCH", "DELETE"], "description": "HTTP method. Defaults to GET." },
          "body": { "type": "string", "description": "Request body. Only sent for methods that take one." },
          "content_type": { "type": "string", "description": "Content-Type for the body. Defaults to application/json." },
          "headers": { "type": "object", "description": "Extra request headers.", "additionalProperties": { "type": "string" } }
        }
        """;

    private readonly IHttpFetcher _fetcher;

    public HttpFetchTool(IHttpFetcher fetcher)
    {
        _fetcher = fetcher ?? throw new ArgumentNullException(nameof(fetcher));
    }

    public ToolSchema Schema { get; } = ToolSchema.Create(
        ToolName,
        "Fetch a URL over HTTP(S) and return the status, headers, and body. Call this whenever "
        + "the answer depends on live web content or an HTTP API. Uses a built-in client — it does "
        + "not shell out to curl or wget.",
        Properties,
        "url");

    public async Task<ToolOutcome> InvokeAsync(
        ToolInvocation invocation,
        CancellationToken cancellationToken = default)
    {
        var url = invocation.GetString("url");
        if (string.IsNullOrWhiteSpace(url))
        {
            return ToolOutcome.Error(invocation.Id, "The 'url' argument is required.");
        }

        var request = new HttpFetchRequest(
            url,
            invocation.GetString("method") ?? "GET",
            ReadHeaders(invocation),
            invocation.GetString("body"),
            invocation.GetString("content_type"));

        try
        {
            var response = await _fetcher.FetchAsync(request, cancellationToken);
            return ToolOutcome.Ok(invocation.Id, Render(response));
        }
        catch (HttpFetchException ex)
        {
            return ToolOutcome.Error(invocation.Id, ex.Message);
        }
        catch (HttpRequestException ex)
        {
            return ToolOutcome.Error(invocation.Id, $"Request failed: {ex.Message}");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return ToolOutcome.Error(invocation.Id, "The request timed out.");
        }
    }

    private static IReadOnlyDictionary<string, string>? ReadHeaders(ToolInvocation invocation)
    {
        if (invocation.Input.ValueKind != JsonValueKind.Object ||
            !invocation.Input.TryGetProperty("headers", out var headers) ||
            headers.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var header in headers.EnumerateObject())
        {
            result[header.Name] = header.Value.ValueKind == JsonValueKind.String
                ? header.Value.GetString() ?? string.Empty
                : header.Value.ToString();
        }

        return result;
    }

    internal static string Render(HttpFetchResponse response)
    {
        var text = new StringBuilder()
            .Append("HTTP ").Append(response.StatusCode).Append('\n')
            .Append("URL: ").Append(response.FinalUrl).Append('\n');

        if (response.ContentType is not null)
        {
            text.Append("Content-Type: ").Append(response.ContentType).Append('\n');
        }

        if (response.Truncated)
        {
            text.Append("Note: body truncated (").Append(response.ByteCount).Append(" bytes total)\n");
        }

        return text.Append('\n').Append(response.Body).ToString();
    }
}
