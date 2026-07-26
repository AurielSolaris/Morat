namespace Cherub.Config;

/// <summary>
/// The watchman's settings, as expressed in the <c>shomer</c> block of config.cfg. Standing grants
/// live here rather than in the generated env.cfg, because a permission the operator granted must
/// survive a <c>repair-env</c> and must be visible in the file they edit by hand.
/// </summary>
public sealed record ShomerToolConfig
{
    /// <summary>Seconds a consent prompt waits before declining on the operator's behalf.</summary>
    public int? ConsentTimeoutSeconds { get; init; }

    /// <summary>
    /// Grant keys never to ask about — <c>fs_write</c>, <c>fs_edit</c>, or <c>shell_run:git</c>.
    /// Every entry here is a question the operator has decided never to be asked again, so the
    /// list is worth keeping short.
    /// </summary>
    public IReadOnlyList<string> AlwaysAllow { get; init; } = [];

    /// <summary>
    /// Whether <c>shell_run</c> is offered to the model at all. Off unless asked for: the watchman
    /// makes execution safe to *use*, but whether an agent should be able to run commands on this
    /// machine at all is the operator's decision, not a default.
    /// </summary>
    public bool? Shell { get; init; }

    /// <summary>Seconds a command may run before it is killed.</summary>
    public int? ShellTimeoutSeconds { get; init; }
}
