namespace Cherub.Tools.Http;

public sealed record HttpFetchRequest(
    string Url,
    string Method = "GET",
    IReadOnlyDictionary<string, string>? Headers = null,
    string? Body = null,
    string? ContentType = null);
