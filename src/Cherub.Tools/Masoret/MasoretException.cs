namespace Cherub.Tools.Masoret;

/// <summary>
/// An edit that was refused. Messages are written for the model to act on: they say what was
/// wrong and what to do about it, because the agent is the only reader who can fix it.
/// </summary>
public sealed class MasoretException : Exception
{
    public MasoretException(string message) : base(message)
    {
    }
}
