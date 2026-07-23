using Cherub.Core.Abstractions;
using Cherub.Core.Agents;
using Cherub.Core.Conversation;
using Cherub.Core.Tools;

namespace Cherub.Tui.Tests;

public class AgentShellTests
{
    private sealed class ScriptedModel : IAgentModel
    {
        private readonly Queue<ModelTurn> _turns;

        public ScriptedModel(params ModelTurn[] turns) => _turns = new Queue<ModelTurn>(turns);

        public int CallCount { get; private set; }

        public Task<ModelTurn> CompleteAsync(AgentRequest request, CancellationToken cancellationToken = default)
        {
            CallCount++;
            return Task.FromResult(_turns.Count > 0 ? _turns.Dequeue() : ModelTurn.OfText("done"));
        }
    }

    private static Agent Agent(IAgentModel model, params ITool[] tools) =>
        new(model, new ToolRegistry(tools), new AgentOptions { Model = "test-model" });

    private static DelegateTool Echo() =>
        DelegateTool.FromText(ToolSchema.Create("echo", "Echoes."), _ => "echoed line one\nline two");

    [Fact]
    public async Task Shows_a_banner_then_answers_a_prompt()
    {
        var console = new RecordingConsole("hello", "/exit");
        var shell = new AgentShell(Agent(new ScriptedModel(ModelTurn.OfText("hi there"))), console, "ollama");

        await shell.RunAsync();

        Assert.Equal("ollama/test-model", Assert.Single(console.Banners));
        Assert.Equal("hi there", Assert.Single(console.Assistant));
        Assert.Single(console.WorkLabels);
    }

    [Fact]
    public async Task Stops_at_end_of_input()
    {
        var console = new RecordingConsole([null]);
        var shell = new AgentShell(Agent(new ScriptedModel()), console, "ollama");

        await shell.RunAsync();

        Assert.Empty(console.Assistant);
    }

    [Fact]
    public async Task Ignores_blank_input()
    {
        var model = new ScriptedModel(ModelTurn.OfText("unused"));
        var console = new RecordingConsole("", "   ", "/exit");

        await new AgentShell(Agent(model), console, "ollama").RunAsync();

        Assert.Equal(0, model.CallCount);
    }

    [Fact]
    public async Task Reset_clears_the_transcript()
    {
        var model = new ScriptedModel(ModelTurn.OfText("one"), ModelTurn.OfText("two"));
        var console = new RecordingConsole("first", "/reset", "second", "/exit");

        await new AgentShell(Agent(model), console, "ollama").RunAsync();

        Assert.Contains("transcript cleared", console.Notices);
        Assert.Equal(2, console.Assistant.Count);
    }

    [Fact]
    public async Task Carries_the_transcript_across_turns()
    {
        var model = new ScriptedModel(ModelTurn.OfText("one"), ModelTurn.OfText("two"));
        var console = new RecordingConsole("first", "second", "/exit");
        AgentRequest? lastRequest = null;

        var recording = new DelegateModel(request =>
        {
            lastRequest = request;
            return model.CompleteAsync(request);
        });

        await new AgentShell(Agent(recording), console, "ollama").RunAsync();

        Assert.Equal(3, lastRequest!.Messages.Count);
    }

    [Fact]
    public async Task Reports_tool_calls_for_the_turn()
    {
        var model = new ScriptedModel(
            ModelTurn.OfToolCalls(ToolInvocation.FromJson("c1", "echo", "{}")),
            ModelTurn.OfText("finished"));
        var console = new RecordingConsole("go", "/exit");

        await new AgentShell(Agent(model, Echo()), console, "ollama").RunAsync();

        var entry = Assert.Single(Assert.Single(console.ToolReports));
        Assert.Equal("echo", entry.Name);
        Assert.False(entry.Failed);
        Assert.Equal("echoed line one", entry.Detail);
    }

    [Fact]
    public async Task Marks_a_failed_tool_call()
    {
        var model = new ScriptedModel(
            ModelTurn.OfToolCalls(ToolInvocation.FromJson("c1", "absent", "{}")),
            ModelTurn.OfText("recovered"));
        var console = new RecordingConsole("go", "/exit");

        await new AgentShell(Agent(model, Echo()), console, "ollama").RunAsync();

        var entry = Assert.Single(Assert.Single(console.ToolReports));
        Assert.True(entry.Failed);
    }

    [Fact]
    public async Task Surfaces_a_backend_failure_without_ending_the_session()
    {
        var console = new RecordingConsole("go", "/exit");
        var shell = new AgentShell(
            Agent(new DelegateModel(_ => throw new HttpRequestException("connection refused"))),
            console,
            "llamacpp");

        await shell.RunAsync();

        Assert.Contains("connection refused", Assert.Single(console.Errors));
    }

    [Fact]
    public async Task Notes_when_the_iteration_limit_stops_the_run()
    {
        var model = new DelegateModel(_ =>
            Task.FromResult(ModelTurn.OfToolCalls(ToolInvocation.FromJson("c1", "echo", "{}"))));
        var agent = new Agent(model, new ToolRegistry(Echo()), new AgentOptions { Model = "m", MaxIterations = 2 });
        var console = new RecordingConsole("go", "/exit");

        await new AgentShell(agent, console, "ollama").RunAsync();

        Assert.Contains(console.Notices, n => n.Contains("iteration limit"));
    }

    [Fact]
    public void Truncates_a_long_tool_result_to_one_line()
    {
        var transcript = new List<AgentMessage>
        {
            AgentMessage.FromAssistant(ModelTurn.OfToolCalls(ToolInvocation.FromJson("c1", "echo", "{}"))),
            AgentMessage.FromToolResults([ToolOutcome.Ok("c1", new string('x', 200))]),
        };

        var entry = Assert.Single(AgentShell.SummariseTools(transcript, 0));

        Assert.Equal(80, entry.Detail.Length);
        Assert.EndsWith("…", entry.Detail);
    }

    private sealed class DelegateModel : IAgentModel
    {
        private readonly Func<AgentRequest, Task<ModelTurn>> _complete;

        public DelegateModel(Func<AgentRequest, Task<ModelTurn>> complete) => _complete = complete;

        public Task<ModelTurn> CompleteAsync(AgentRequest request, CancellationToken cancellationToken = default) =>
            _complete(request);
    }
}
