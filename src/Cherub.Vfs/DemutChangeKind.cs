namespace Cherub.Vfs;

/// <summary>What a staged change would do to the real project if it were accepted.</summary>
public enum DemutChangeKind
{
    /// <summary>The file does not exist yet.</summary>
    Created,

    /// <summary>The file exists and its contents would change.</summary>
    Modified,

    /// <summary>The file exists and would be removed.</summary>
    Deleted,
}
