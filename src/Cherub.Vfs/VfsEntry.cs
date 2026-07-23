namespace Cherub.Vfs;

/// <summary>One entry in a directory listing, addressed only by its virtual path.</summary>
public sealed record VfsEntry(VirtualPath Path, bool IsDirectory, long Size);
