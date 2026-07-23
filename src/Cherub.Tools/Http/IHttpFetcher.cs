namespace Cherub.Tools.Http;

/// <summary>Retrieves a URL. The seam that lets tests run without a network.</summary>
public interface IHttpFetcher
{
    Task<HttpFetchResponse> FetchAsync(HttpFetchRequest request, CancellationToken cancellationToken = default);
}
