namespace Cherub.Tools.Http;

/// <summary>A fetch rejected by policy or aborted by a limit — not a transport failure.</summary>
public sealed class HttpFetchException : Exception
{
    public HttpFetchException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
