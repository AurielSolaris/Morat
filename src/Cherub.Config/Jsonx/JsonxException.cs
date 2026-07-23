namespace Cherub.Config.Jsonx;

public sealed class JsonxException : Exception
{
    public JsonxException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
