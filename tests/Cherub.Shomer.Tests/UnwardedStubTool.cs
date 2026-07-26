using Cherub.Core.Abstractions;
using Cherub.Core.Conversation;
using Cherub.Core.Tools;

namespace Cherub.Shomer.Tests;

/// <summary>A tool that cannot describe its own consent, for the composition-time refusal.</summary>
internal sealed class UnwardedStubTool : ITool
{
    public ToolSchema Schema { get; } = ToolSchema.Create("stub_bare", "A tool with no ward.");

    public Task<ToolOutcome> InvokeAsync(
        ToolInvocation invocation,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(ToolOutcome.Ok(invocation.Id, "ran"));
}
