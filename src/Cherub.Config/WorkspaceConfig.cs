namespace Cherub.Config;

/// <summary>The working-copy settings, as expressed in the <c>workspace</c> block of config.cfg.</summary>
public sealed record WorkspaceConfig
{
    /// <summary>
    /// Whether the agent writes to a working copy you review before anything reaches the project.
    /// On by default: it is both the safer mode and the better one to review in, since a whole
    /// change set read as a diff tells you more than a stream of per-write approvals.
    /// Turn it off to have the agent write straight through, asking before each change instead.
    /// </summary>
    public bool? Staged { get; init; }
}
