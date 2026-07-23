using Cherub.Core.Abstractions;
using Cherub.Core.Agents;
using Cherub.Core.Conversation;
using Cherub.Core.Tools;

namespace Cherub.Core.Tests.Agents;

public class AgentTests
{
    private static ToolRegistry Registry(params ITool[] tools) => new(tools);

    private static DelegateTool EchoTool(string name = "echo") =>
        DelegateTool.FromText(
            ToolSchema.Create(name, "Echoes its input."),
            invocation => $"echo:{invocation.GetString("value")}");

    [Fact]
    public async Task Returns_text_without_calling_tools()
    {
        var model = new ScriptedModel(ModelTurn.OfText("done"));
        var agent = new Agent(model, Registry());

        var result = await agent.RunAsync("hello");

        Assert.Equal("done", result.Text);
        Assert.Equal(1, result.Iterations);
        Assert.Equal(AgentStopReason.Completed, result.StopReason);
        Assert.Equal(1, model.CallCount);
    }

    [Fact]
    public async Task Runs_requested_tool_and_feeds_result_back()
    {
        var model = new ScriptedModel(
            ModelTurn.OfToolCalls(ToolInvocation.FromJson("call_1", "echo", """{"value":"hi"}""")),
            ModelTurn.OfText("final"));
        var agent = new Agent(model, Registry(EchoTool()));

        var result = await agent.RunAsync("use the tool");

        Assert.Equal("final", result.Text);
        Assert.Equal(2, result.Iterations);

        var followUp = model.Requests[1].Messages;
        var toolResult = Assert.Single(followUp[^1].ToolResults);
        Assert.Equal("call_1", toolResult.ToolUseId);
        Assert.Equal("echo:hi", toolResult.Content);
        Assert.False(toolResult.IsError);
    }

    [Fact]
    public async Task Returns_all_results_for_parallel_calls_in_one_message()
    {
        var model = new ScriptedModel(
            ModelTurn.OfToolCalls(
                ToolInvocation.FromJson("a", "echo", """{"value":"1"}"""),
                ToolInvocation.FromJson("b", "echo", """{"value":"2"}""")),
            ModelTurn.OfText("final"));
        var agent = new Agent(model, Registry(EchoTool()));

        await agent.RunAsync("go");

        var results = model.Requests[1].Messages[^1].ToolResults;
        Assert.Equal(["a", "b"], results.Select(r => r.ToolUseId));
    }

    [Fact]
    public async Task Reports_unknown_tool_as_an_error_result_rather_than_throwing()
    {
        var model = new ScriptedModel(
            ModelTurn.OfToolCalls(ToolInvocation.FromJson("call_1", "missing", "{}")),
            ModelTurn.OfText("recovered"));
        var agent = new Agent(model, Registry(EchoTool()));

        var result = await agent.RunAsync("go");

        var toolResult = Assert.Single(model.Requests[1].Messages[^1].ToolResults);
        Assert.True(toolResult.IsError);
        Assert.Contains("missing", toolResult.Content);
        Assert.Equal("recovered", result.Text);
    }

    [Fact]
    public async Task Converts_a_throwing_tool_into_an_error_result()
    {
        var exploding = new DelegateTool(
            ToolSchema.Create("boom", "Always fails."),
            (_, _) => throw new InvalidOperationException("kaboom"));
        var model = new ScriptedModel(
            ModelTurn.OfToolCalls(ToolInvocation.FromJson("call_1", "boom", "{}")),
            ModelTurn.OfText("handled"));
        var agent = new Agent(model, Registry(exploding));

        await agent.RunAsync("go");

        var toolResult = Assert.Single(model.Requests[1].Messages[^1].ToolResults);
        Assert.True(toolResult.IsError);
        Assert.Contains("kaboom", toolResult.Content);
    }

    [Fact]
    public async Task Stops_at_the_iteration_limit_when_the_model_keeps_calling_tools()
    {
        var loop = Enumerable
            .Range(0, 10)
            .Select(i => ModelTurn.OfToolCalls(ToolInvocation.FromJson($"c{i}", "echo", "{}")))
            .ToArray();
        var agent = new Agent(new ScriptedModel(loop), Registry(EchoTool()), new AgentOptions { MaxIterations = 3 });

        var result = await agent.RunAsync("spin");

        Assert.Equal(AgentStopReason.IterationLimit, result.StopReason);
        Assert.Equal(3, result.Iterations);
    }

    [Fact]
    public async Task Passes_tool_schemas_and_options_to_the_model()
    {
        var model = new ScriptedModel(ModelTurn.OfText("ok"));
        var options = new AgentOptions { SystemPrompt = "be careful", Effort = ReasoningEffort.Max };
        var agent = new Agent(model, Registry(EchoTool()), options);

        await agent.RunAsync("hello");

        var request = model.Requests[0];
        Assert.Equal("echo", Assert.Single(request.Tools).Name);
        Assert.Equal("be careful", request.Options.SystemPrompt);
        Assert.Equal(ReasoningEffort.Max, request.Options.Effort);
    }

    [Fact]
    public async Task Continues_an_existing_transcript()
    {
        var model = new ScriptedModel(ModelTurn.OfText("second"));
        var agent = new Agent(model, Registry());

        var first = await new Agent(new ScriptedModel(ModelTurn.OfText("first")), Registry()).RunAsync("one");
        var result = await agent.ContinueAsync([.. first.Transcript, AgentMessage.FromUser("two")]);

        Assert.Equal("second", result.Text);
        Assert.Equal(4, result.Transcript.Count);
    }

    [Fact]
    public async Task Accumulates_token_usage_across_iterations()
    {
        var model = new ScriptedModel(
            new ModelTurn(null, [ToolInvocation.FromJson("c1", "echo", "{}")], "tool_use", new TokenUsage(10, 4)),
            new ModelTurn("done", [], "end_turn", new TokenUsage(6, 3)));
        var agent = new Agent(model, Registry(EchoTool()));

        var result = await agent.RunAsync("go");

        Assert.Equal(16, result.Usage.InputTokens);
        Assert.Equal(7, result.Usage.OutputTokens);
    }

    [Fact]
    public void UseModel_switches_the_model_for_later_turns()
    {
        var agent = new Agent(new ScriptedModel(), Registry(), new AgentOptions { Model = "a" });

        agent.UseModel("b");

        Assert.Equal("b", agent.Options.Model);
    }

    [Fact]
    public async Task Honours_cancellation()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var agent = new Agent(new ScriptedModel(ModelTurn.OfText("never")), Registry());

        await Assert.ThrowsAsync<OperationCanceledException>(() => agent.RunAsync("go", cts.Token));
    }
}
