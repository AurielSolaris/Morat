namespace Cherub.Tools.Http;

public sealed record HttpFetchResponse(
    int StatusCode,
    string FinalUrl,
    string? ContentType,
    string Body,
    bool Truncated,
    long ByteCount)
{
    public bool IsSuccess => StatusCode is >= 200 and < 300;
}
