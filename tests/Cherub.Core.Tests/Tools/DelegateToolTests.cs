using Cherub.Core.Conversation;
using Cherub.Core.Tools;

namespace Cherub.Core.Tests.Tools;

public class DelegateToolTests
{
    private static readonly ToolSchema Schema = ToolSchema.Create(
        "greet",
        "Greets someone.",
        """{ "name": { "type": "string" } }""",
        "name");

    [Fact]
    public async Task FromText_wraps_the_return_value_as_a_successful_outcome()
    {
        var tool = DelegateTool.FromText(Schema, invocation => $"hello {invocation.GetString("name")}");

        var outcome = await tool.InvokeAsync(ToolInvocation.FromJson("id1", "greet", """{"name":"ada"}"""));

        Assert.Equal("hello ada", outcome.Content);
        Assert.Equal("id1", outcome.ToolUseId);
        Assert.False(outcome.IsError);
    }

    [Fact]
    public async Task Passes_the_cancellation_token_through()
    {
        using var cts = new CancellationTokenSource();
        CancellationToken observed = default;
        var tool = new DelegateTool(Schema, (invocation, token) =>
        {
            observed = token;
            return Task.FromResult(ToolOutcome.Ok(invocation.Id, "ok"));
        });

        await tool.InvokeAsync(ToolInvocation.FromJson("id1", "greet", "{}"), cts.Token);

        Assert.Equal(cts.Token, observed);
    }

    [Fact]
    public void Requires_a_schema_and_a_handler()
    {
        Assert.Throws<ArgumentNullException>(() => new DelegateTool(null!, (_, _) => null!));
        Assert.Throws<ArgumentNullException>(() => new DelegateTool(Schema, null!));
    }
}
