using System.Buffers;
using System.Net;
using System.Net.Http.Headers;
using System.Text;

namespace Cherub.Tools.Http;

/// <summary>
/// Built-in HTTP retrieval on <see cref="HttpClient"/> — no curl, wget, or any other
/// external binary. Redirects are followed by hand so each hop is re-validated, and the
/// body is read through a byte cap so a large response cannot exhaust memory.
/// </summary>
public sealed class HttpFetcher : IHttpFetcher, IDisposable
{
    private readonly HttpClient _client;
    private readonly bool _ownsClient;
    private readonly HttpFetchOptions _options;

    public HttpFetcher(HttpFetchOptions? options = null, HttpClient? client = null)
    {
        _options = options ?? new HttpFetchOptions();
        _ownsClient = client is null;
        _client = client ?? new HttpClient(new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            AutomaticDecompression = DecompressionMethods.All,
            ConnectTimeout = _options.Timeout,
        });
    }

    public async Task<HttpFetchResponse> FetchAsync(
        HttpFetchRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var uri = UrlGuard.Parse(request.Url, _options);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_options.Timeout);
        var token = timeout.Token;

        for (var hop = 0; ; hop++)
        {
            await UrlGuard.EnsureRoutableAsync(uri, _options, token);

            using var message = BuildMessage(request, uri, hop);
            using var response = await _client.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, token);

            if (TryGetRedirect(response, uri, out var next))
            {
                if (hop >= _options.MaxRedirects)
                {
                    throw new HttpFetchException($"Exceeded {_options.MaxRedirects} redirects for '{request.Url}'.");
                }

                uri = UrlGuard.Check(next, _options);
                continue;
            }

            return await ReadResponseAsync(response, uri, token);
        }
    }

    private HttpRequestMessage BuildMessage(HttpFetchRequest request, Uri uri, int hop)
    {
        // A redirected request becomes a GET, matching browser behaviour for 301/302/303.
        var method = hop == 0 ? new HttpMethod(request.Method.ToUpperInvariant()) : HttpMethod.Get;
        var message = new HttpRequestMessage(method, uri);
        message.Headers.TryAddWithoutValidation("User-Agent", _options.UserAgent);
        message.Headers.TryAddWithoutValidation("Accept", "*/*");

        if (request.Headers is not null)
        {
            foreach (var (name, value) in request.Headers)
            {
                message.Headers.TryAddWithoutValidation(name, value);
            }
        }

        if (hop == 0 && request.Body is not null && method != HttpMethod.Get && method != HttpMethod.Head)
        {
            message.Content = new StringContent(
                request.Body,
                Encoding.UTF8,
                request.ContentType ?? "application/json");
        }

        return message;
    }

    private static bool TryGetRedirect(HttpResponseMessage response, Uri current, out Uri target)
    {
        target = current;
        var isRedirect = (int)response.StatusCode is 301 or 302 or 303 or 307 or 308;
        if (!isRedirect || response.Headers.Location is null)
        {
            return false;
        }

        target = new Uri(current, response.Headers.Location);
        return true;
    }

    private async Task<HttpFetchResponse> ReadResponseAsync(
        HttpResponseMessage response,
        Uri uri,
        CancellationToken cancellationToken)
    {
        var contentType = response.Content.Headers.ContentType;
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var (bytes, truncated, total) = await ReadCappedAsync(stream, _options.MaxResponseBytes, cancellationToken);

        var body = IsTextual(contentType)
            ? Decode(bytes, contentType)
            : $"[{bytes.Length} bytes of {contentType?.MediaType ?? "unknown"} content, not decoded as text]";

        return new HttpFetchResponse(
            (int)response.StatusCode,
            uri.ToString(),
            contentType?.ToString(),
            body,
            truncated,
            total);
    }

    private static async Task<(byte[] Bytes, bool Truncated, long Total)> ReadCappedAsync(
        Stream stream,
        int cap,
        CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        var chunk = ArrayPool<byte>.Shared.Rent(16 * 1024);
        try
        {
            int read;
            while (buffer.Length <= cap &&
                   (read = await stream.ReadAsync(chunk, cancellationToken)) > 0)
            {
                buffer.Write(chunk, 0, read);
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(chunk);
        }

        var total = buffer.Length;
        var kept = (int)Math.Min(total, cap);
        return (buffer.GetBuffer().AsSpan(0, kept).ToArray(), total > cap, total);
    }

    private static bool IsTextual(MediaTypeHeaderValue? contentType)
    {
        var media = contentType?.MediaType;
        if (string.IsNullOrEmpty(media))
        {
            return true;  // servers that omit the header are usually serving text
        }

        return media.StartsWith("text/", StringComparison.OrdinalIgnoreCase)
            || media.Contains("json", StringComparison.OrdinalIgnoreCase)
            || media.Contains("xml", StringComparison.OrdinalIgnoreCase)
            || media.Contains("javascript", StringComparison.OrdinalIgnoreCase)
            || media.Contains("urlencoded", StringComparison.OrdinalIgnoreCase);
    }

    private static string Decode(byte[] bytes, MediaTypeHeaderValue? contentType)
    {
        try
        {
            return contentType?.CharSet is { Length: > 0 } charset
                ? Encoding.GetEncoding(charset.Trim('"')).GetString(bytes)
                : Encoding.UTF8.GetString(bytes);
        }
        catch (ArgumentException)
        {
            return Encoding.UTF8.GetString(bytes);
        }
    }

    public void Dispose()
    {
        if (_ownsClient)
        {
            _client.Dispose();
        }
    }
}
