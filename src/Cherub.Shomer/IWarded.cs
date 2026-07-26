using Cherub.Core.Conversation;

namespace Cherub.Shomer;

/// <summary>
/// Implemented by a tool that can say, for one specific call, what consent it needs. The tool
/// describes itself rather than the gate guessing from a name, because only the tool can render
/// a useful preview — the diff it is about to apply, the command it is about to run.
/// </summary>
public interface IWarded
{
    /// <summary>
    /// The consent this call needs, or <c>null</c> for a call that needs none — a no-op edit, or
    /// arguments too malformed to act on, which the tool itself should reject with a better
    /// message than the watchman could.
    /// </summary>
    ShomerRequest? Describe(ToolInvocation invocation);
}
