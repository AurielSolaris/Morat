using Cherub.Core.Abstractions;
using Cherub.Core.Conversation;

namespace Cherub.Core.Tools;

/// <summary>A tool defined by a lambda — the shortest path from a function to a model capability.</summary>
public sealed class DelegateTool : ITool
{
    private readonly Func<ToolInvocation, CancellationToken, Task<ToolOutcome>> _handler;

    public DelegateTool(ToolSchema schema, Func<ToolInvocation, CancellationToken, Task<ToolOutcome>> handler)
    {
        Schema = schema ?? throw new ArgumentNullException(nameof(schema));
        _handler = handler ?? throw new ArgumentNullException(nameof(handler));
    }

    public ToolSchema Schema { get; }

    public Task<ToolOutcome> InvokeAsync(ToolInvocation invocation, CancellationToken cancellationToken = default) =>
        _handler(invocation, cancellationToken);

    /// <summary>Wraps a synchronous function that returns the tool's textual result.</summary>
    public static DelegateTool FromText(ToolSchema schema, Func<ToolInvocation, string> handler) =>
        new(schema, (invocation, _) => Task.FromResult(ToolOutcome.Ok(invocation.Id, handler(invocation))));
}
