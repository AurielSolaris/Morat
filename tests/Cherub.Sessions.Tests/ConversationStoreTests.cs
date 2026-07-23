using Cherub.Core.Conversation;
using Cherub.Sessions;

namespace Cherub.Sessions.Tests;

public class ConversationStoreTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("cherub-conv-").FullName;

    public void Dispose()
    {
        try
        {
            Directory.Delete(_dir, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    private ConversationStore Store() => new(_dir);

    private static ConversationRecord Record(string id, IReadOnlyList<AgentMessage>? messages = null) =>
        new(id, DateTimeOffset.Now, DateTimeOffset.Now, "openrouter", "some/model",
            messages ?? [AgentMessage.FromUser("hello")]);

    [Fact]
    public void Round_trips_a_transcript_including_tool_calls_and_results()
    {
        var call = ToolInvocation.FromJson("call-1", "fs_read", """{ "path": "/work/README.md" }""");
        var transcript = new List<AgentMessage>
        {
            AgentMessage.FromUser("read the readme"),
            new(MessageRole.Assistant, "on it", [call], []),
            AgentMessage.FromToolResults([ToolOutcome.Ok("call-1", "# Cherub")]),
            new(MessageRole.Assistant, "done", [], []),
        };
        var store = Store();
        store.Save(Record("conv-a", transcript));

        var loaded = store.Load("conv-a");

        Assert.NotNull(loaded);
        Assert.Equal(4, loaded.Messages.Count);
        Assert.Equal("fs_read", loaded.Messages[1].ToolCalls[0].Name);
        Assert.Equal("/work/README.md", loaded.Messages[1].ToolCalls[0].GetString("path"));
        Assert.Equal("# Cherub", loaded.Messages[2].ToolResults[0].Content);
        Assert.Equal(MessageRole.Assistant, loaded.Messages[3].Role);
    }

    [Fact]
    public void A_saved_conversation_is_a_readable_indented_json_file()
    {
        Store().Save(Record("conv-b"));

        var text = File.ReadAllText(Path.Combine(_dir, "conv-b.json"));

        Assert.Contains("\n", text);                 // indented, not a single line
        Assert.Contains("\"role\": \"User\"", text);  // enum written as a name, not a number
    }

    [Fact]
    public void Load_returns_null_for_an_unknown_id()
    {
        Assert.Null(Store().Load("nope"));
    }

    [Fact]
    public void List_orders_by_most_recent_activity()
    {
        var store = Store();
        store.Save(new ConversationRecord("older", DateTimeOffset.Now.AddHours(-2),
            DateTimeOffset.Now.AddHours(-2), "p", "m", [AgentMessage.FromUser("x")]));
        store.Save(new ConversationRecord("newer", DateTimeOffset.Now.AddHours(-1),
            DateTimeOffset.Now, "p", "m", [AgentMessage.FromUser("y")]));

        var ids = store.List().Select(r => r.Id).ToList();

        Assert.Equal(["newer", "older"], ids);
    }

    [Fact]
    public void Resolve_matches_a_full_id_and_an_unambiguous_prefix()
    {
        var store = Store();
        store.Save(Record("20260724-101010-aa"));
        store.Save(Record("20260724-121212-bb"));

        Assert.Equal("20260724-101010-aa", store.Resolve("20260724-101010-aa"));
        Assert.Equal("20260724-121212-bb", store.Resolve("20260724-12"));  // unique prefix
    }

    [Fact]
    public void Resolve_returns_null_when_a_prefix_is_ambiguous()
    {
        var store = Store();
        store.Save(Record("20260724-101010-aa"));
        store.Save(Record("20260724-101010-bb"));

        Assert.Null(store.Resolve("20260724-1010"));  // matches both
    }

    [Fact]
    public void New_ids_are_sortable_and_unique()
    {
        var store = Store();

        var a = store.NewId();
        var b = store.NewId();

        Assert.Matches(@"^\d{8}-\d{6}-[0-9a-z]{2}$", a);
        Assert.NotEqual(a, b);
    }

    [Fact]
    public void An_id_with_path_separators_is_refused()
    {
        Assert.Throws<ArgumentException>(() => Store().Save(Record("../escape")));
    }

    [Fact]
    public void A_corrupt_file_is_skipped_by_list()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(Path.Combine(_dir, "broken.json"), "{ not json");
        Store().Save(Record("good"));

        var ids = Store().List().Select(r => r.Id).ToList();

        Assert.Equal(["good"], ids);
    }
}
