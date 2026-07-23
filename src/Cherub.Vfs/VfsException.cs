namespace Cherub.Vfs;

/// <summary>
/// A VFS failure phrased only in virtual terms. Messages must never carry a host path — hiding
/// it is the whole point of the layer — so everything thrown here names the virtual path.
/// </summary>
public sealed class VfsException : Exception
{
    public VfsException(string message) : base(message)
    {
    }

    public VfsException(string message, Exception inner) : base(message, inner)
    {
    }
}
