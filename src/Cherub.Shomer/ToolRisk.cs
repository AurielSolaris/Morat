namespace Cherub.Shomer;

/// <summary>
/// How much a tool call can cost if it was the wrong one. The watchman asks about everything
/// above <see cref="ReadOnly"/>; reads run unannounced because stopping to approve each one
/// trains the operator to approve without looking.
/// </summary>
public enum ToolRisk
{
    /// <summary>Observes without changing anything. Runs silently.</summary>
    ReadOnly,

    /// <summary>Changes state the operator owns — a file write, a rename, a delete.</summary>
    Mutating,

    /// <summary>Runs arbitrary code on the host. Unbounded, so it is always the strictest case.</summary>
    Executing,
}
