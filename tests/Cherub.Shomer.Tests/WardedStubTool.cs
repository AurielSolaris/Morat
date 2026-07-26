using System.Text.Json;
using Cherub.Core.Abstractions;
using Cherub.Core.Conversation;
using Cherub.Core.Tools;

namespace Cherub.Shomer.Tests;

/// <summary>A self-describing tool that records whether it actually ran.</summary>
internal sealed class WardedStubTool : ITool, IWarded
{
    public const string Name = "stub_write";

    public ToolSchema Schema { get; } = ToolSchema.Create(Name, "A stub that records its calls.");

    public int Calls { get; private set; }

    /// <summary>Set to null to model a call that needs no consent.</summary>
    public Func<ToolInvocation, ShomerRequest?> Description { get; init; } =
        _ => new ShomerRequest(Name, ToolRisk.Mutating, "/work/file.txt");

    public ShomerRequest? Describe(ToolInvocation invocation) => Description(invocation);

    public Task<ToolOutcome> InvokeAsync(
        ToolInvocation invocation,
        CancellationToken cancellationToken = default)
    {
        Calls++;
        return Task.FromResult(ToolOutcome.Ok(invocation.Id, "ran"));
    }

    public static ToolInvocation Call() =>
        new("call-1", Name, JsonDocument.Parse("{}").RootElement.Clone());
}
