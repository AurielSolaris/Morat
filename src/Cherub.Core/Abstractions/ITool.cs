using Cherub.Core.Conversation;
using Cherub.Core.Tools;

namespace Cherub.Core.Abstractions;

/// <summary>A capability the agent can invoke. One tool per file.</summary>
public interface ITool
{
    ToolSchema Schema { get; }

    Task<ToolOutcome> InvokeAsync(ToolInvocation invocation, CancellationToken cancellationToken = default);
}
