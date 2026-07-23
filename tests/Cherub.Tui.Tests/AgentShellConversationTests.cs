using Cherub.Core.Abstractions;
using Cherub.Core.Agents;
using Cherub.Core.Conversation;
using Cherub.Core.Tools;

namespace Cherub.Tui.Tests;

public class AgentShellConversationTests
{
    private sealed class OkModel : IAgentModel
    {
        private readonly string? _text;

        public OkModel(string? text = "ok") => _text = text;

        public Task<ModelTurn> CompleteAsync(AgentRequest request, CancellationToken cancellationToken = default) =>
            Task.FromResult(new ModelTurn(_text, [], "stop", null));
    }

    private static Agent Agent(IAgentModel model) =>
        new(model, new ToolRegistry(), new AgentOptions { Model = "start-model" });

    [Fact]
    public async Task A_turn_starts_and_saves_a_conversation()
    {
        var store = new RecordingConversationStore();
        var console = new RecordingConsole("hello", "/exit");

        await new AgentShell(Agent(new OkModel()), console, "openrouter", null, store).RunAsync();

        var save = Assert.Single(store.Saves);
        Assert.Equal("conv-1", save.Id);
        Assert.True(save.Count >= 2);  // at least the user prompt and the assistant reply
    }

    [Fact]
    public async Task Reset_starts_a_new_conversation_for_the_next_turn()
    {
        var store = new RecordingConversationStore();
        var console = new RecordingConsole("first", "/reset", "second", "/exit");

        await new AgentShell(Agent(new OkModel()), console, "openrouter", null, store).RunAsync();

        Assert.Equal(["conv-1", "conv-2"], store.Saves.Select(s => s.Id));
    }

    [Fact]
    public async Task List_reports_when_nothing_is_saved()
    {
        var console = new RecordingConsole("/list", "/exit");

        await new AgentShell(Agent(new OkModel()), console, "openrouter", null, new RecordingConversationStore())
            .RunAsync();

        Assert.Contains(console.Notices, n => n.Contains("no saved conversations"));
    }

    [Fact]
    public async Task List_shows_saved_conversations()
    {
        var store = new RecordingConversationStore();
        store.Summaries.Add(new ConversationSummary("20260724-101010-aa", DateTimeOffset.Now, "read the readme", 4));
        var console = new RecordingConsole("/list", "/exit");

        await new AgentShell(Agent(new OkModel()), console, "openrouter", null, store).RunAsync();

        Assert.Contains(console.Notices, n => n.Contains("20260724-101010-aa") && n.Contains("read the readme"));
    }

    [Fact]
    public async Task Resume_loads_a_stored_conversation()
    {
        var store = new RecordingConversationStore();
        store.Stored["conv-x"] = [AgentMessage.FromUser("earlier"), AgentMessage.FromUser("history")];
        var console = new RecordingConsole("/resume conv-x", "/exit");

        await new AgentShell(Agent(new OkModel()), console, "openrouter", null, store).RunAsync();

        Assert.Contains(console.Notices, n => n.Contains("resumed conv-x") && n.Contains("2 messages"));
    }

    [Fact]
    public async Task Resume_reports_an_unknown_id()
    {
        var console = new RecordingConsole("/resume nope", "/exit");

        await new AgentShell(Agent(new OkModel()), console, "openrouter", null, new RecordingConversationStore())
            .RunAsync();

        Assert.Contains(console.Errors, e => e.Contains("no conversation matches 'nope'"));
    }

    [Fact]
    public async Task An_empty_model_response_is_explained_not_shown_as_a_blank()
    {
        var console = new RecordingConsole("hello", "/exit");

        await new AgentShell(Agent(new OkModel(text: null)), console, "openrouter").RunAsync();

        Assert.Contains(console.Notices, n => n.Contains("empty response"));
        Assert.Empty(console.Assistant);  // no blank panel was drawn
    }
}
