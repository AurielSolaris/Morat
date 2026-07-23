using Cherub.Core.Abstractions;
using Cherub.Core.Agents;
using Cherub.Core.Conversation;
using Cherub.Core.Tools;

namespace Cherub.Tui.Tests;

public class AgentShellCommandsTests
{
    private sealed class CatalogModel : IAgentModel, IModelCatalog
    {
        private readonly TokenUsage? _usage;
        private readonly IReadOnlyList<ModelInfo> _models;

        public CatalogModel(TokenUsage? usage = null, IReadOnlyList<ModelInfo>? models = null)
        {
            _usage = usage;
            _models = models ?? [];
        }

        public AgentRequest? LastRequest { get; private set; }

        public Task<ModelTurn> CompleteAsync(AgentRequest request, CancellationToken cancellationToken = default)
        {
            LastRequest = request;
            return Task.FromResult(new ModelTurn("ok", [], "end_turn", _usage));
        }

        public Task<IReadOnlyList<ModelInfo>> ListModelsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(_models);
    }

    private sealed class PlainModel : IAgentModel
    {
        public Task<ModelTurn> CompleteAsync(AgentRequest request, CancellationToken cancellationToken = default) =>
            Task.FromResult(ModelTurn.OfText("ok"));
    }

    private sealed class RecordingModelStore : IModelStore
    {
        private readonly Exception? _fail;

        public RecordingModelStore(Exception? fail = null) => _fail = fail;

        public List<string> Saved { get; } = [];

        public void Save(string model)
        {
            if (_fail is not null)
            {
                throw _fail;
            }

            Saved.Add(model);
        }
    }

    private static Agent Agent(IAgentModel model) =>
        new(model, new ToolRegistry(), new AgentOptions { Model = "start-model" });

    [Fact]
    public async Task Model_with_no_argument_shows_the_current_model()
    {
        var console = new RecordingConsole("/model", "/exit");

        await new AgentShell(Agent(new PlainModel()), console, "openrouter").RunAsync();

        Assert.Contains(console.Notices, n => n.Contains("openrouter/start-model"));
    }

    [Fact]
    public async Task Model_with_an_id_switches_for_the_next_turn()
    {
        var model = new CatalogModel();
        var console = new RecordingConsole("/model moonshotai/kimi-k2.5", "hello", "/exit");

        await new AgentShell(Agent(model), console, "openrouter").RunAsync();

        Assert.Contains(console.Notices, n => n.Contains("model set to openrouter/moonshotai/kimi-k2.5"));
        Assert.Equal("moonshotai/kimi-k2.5", model.LastRequest!.Options.Model);
    }

    [Fact]
    public async Task Model_with_an_id_persists_via_the_store()
    {
        var store = new RecordingModelStore();
        var console = new RecordingConsole("/model new/model", "/exit");

        await new AgentShell(Agent(new PlainModel()), console, "openrouter", store).RunAsync();

        Assert.Equal("new/model", Assert.Single(store.Saved));
        Assert.Contains(console.Notices, n => n.Contains("saved to config.cfg"));
    }

    [Fact]
    public async Task A_persistence_failure_is_reported_but_the_session_keeps_the_model()
    {
        var store = new RecordingModelStore(new IOException("disk full"));
        var console = new RecordingConsole("/model new/model", "/exit");
        var agent = Agent(new PlainModel());

        await new AgentShell(agent, console, "openrouter", store).RunAsync();

        Assert.Equal("new/model", agent.Options.Model);
        Assert.Contains(console.Errors, e => e.Contains("couldn't save") && e.Contains("this session only"));
    }

    [Fact]
    public async Task Without_a_store_the_switch_is_in_memory_only()
    {
        var console = new RecordingConsole("/model x", "/exit");

        await new AgentShell(Agent(new PlainModel()), console, "openrouter").RunAsync();

        Assert.DoesNotContain(console.Notices, n => n.Contains("saved to config.cfg"));
    }

    [Fact]
    public async Task Usage_before_any_turn_reports_nothing_yet()
    {
        var console = new RecordingConsole("/usage", "/exit");

        await new AgentShell(Agent(new PlainModel()), console, "openrouter").RunAsync();

        Assert.Contains(console.Notices, n => n.Contains("no requests yet"));
    }

    [Fact]
    public async Task Usage_accumulates_reported_tokens_across_turns()
    {
        var model = new CatalogModel(usage: new TokenUsage(10, 5));
        var console = new RecordingConsole("hello", "again", "/usage", "/exit");

        await new AgentShell(Agent(model), console, "openrouter").RunAsync();

        // Two turns of 10 in / 5 out.
        Assert.Contains(console.Notices, n => n.Contains("20 in") && n.Contains("10 out") && n.Contains("30 tokens"));
    }

    [Fact]
    public async Task Usage_notes_when_the_provider_reports_nothing()
    {
        var console = new RecordingConsole("hello", "/usage", "/exit");

        await new AgentShell(Agent(new PlainModel()), console, "ollama").RunAsync();

        Assert.Contains(console.Notices, n => n.Contains("did not report token counts"));
    }

    [Fact]
    public async Task Models_lists_what_the_catalog_returns()
    {
        var models = new List<ModelInfo>
        {
            new("openai/gpt-4", "GPT-4", 8192, 30m, 60m),
            new("moonshotai/kimi-k2.5", "Kimi"),
        };
        var console = new RecordingConsole("/models", "/exit");

        await new AgentShell(Agent(new CatalogModel(models: models)), console, "openrouter").RunAsync();

        Assert.Contains(console.Notices, n => n.Contains("openai/gpt-4") && n.Contains("ctx 8,192"));
        Assert.Contains(console.Notices, n => n.Contains("moonshotai/kimi-k2.5"));
    }

    [Fact]
    public async Task Models_filters_by_the_search_term()
    {
        var models = new List<ModelInfo>
        {
            new("openai/gpt-4"),
            new("moonshotai/kimi-k2.5"),
        };
        var console = new RecordingConsole("/models kimi", "/exit");

        await new AgentShell(Agent(new CatalogModel(models: models)), console, "openrouter").RunAsync();

        Assert.Contains(console.Notices, n => n.Contains("moonshotai/kimi-k2.5"));
        Assert.DoesNotContain(console.Notices, n => n.Contains("openai/gpt-4"));
    }

    [Fact]
    public async Task Models_is_unsupported_when_the_backend_has_no_catalog()
    {
        var console = new RecordingConsole("/models", "/exit");

        await new AgentShell(Agent(new PlainModel()), console, "ollama").RunAsync();

        Assert.Contains(console.Notices, n => n.Contains("isn't supported"));
    }

    [Fact]
    public async Task Help_lists_the_commands()
    {
        var console = new RecordingConsole("/help", "/exit");

        await new AgentShell(Agent(new PlainModel()), console, "openrouter").RunAsync();

        Assert.Contains(console.Notices, n => n.Contains("/model"));
        Assert.Contains(console.Notices, n => n.Contains("/usage"));
    }

    [Fact]
    public async Task An_unknown_command_is_reported()
    {
        var console = new RecordingConsole("/nope", "/exit");

        await new AgentShell(Agent(new PlainModel()), console, "openrouter").RunAsync();

        Assert.Contains(console.Errors, e => e.Contains("unknown command"));
    }
}
