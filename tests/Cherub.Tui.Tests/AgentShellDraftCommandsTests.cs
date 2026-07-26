using Cherub.Core.Abstractions;
using Cherub.Core.Agents;
using Cherub.Core.Conversation;
using Cherub.Core.Tools;

namespace Cherub.Tui.Tests;

public class AgentShellDraftCommandsTests
{
    private sealed class QuietModel : IAgentModel
    {
        public Task<ModelTurn> CompleteAsync(AgentRequest request, CancellationToken cancellationToken = default) =>
            Task.FromResult(ModelTurn.OfText("done"));
    }

    private static DraftChange Change(string path, int added = 2, int removed = 1) =>
        new(path, $"modify {path}", added, removed);

    private static async Task<RecordingConsole> RunAsync(RecordingWorkspaceDraft? draft, params string[] input)
    {
        var console = new RecordingConsole([.. input, "/exit"]);
        var shell = new AgentShell(
            new Agent(new QuietModel(), new ToolRegistry()), console, "ollama", draft: draft);

        await shell.RunAsync();
        return console;
    }

    private static RecordingWorkspaceDraft Draft(params string[] paths)
    {
        var draft = new RecordingWorkspaceDraft();
        draft.Changes.AddRange(paths.Select(p => Change(p)));
        return draft;
    }

    [Fact]
    public async Task Shows_the_diff_for_everything_staged()
    {
        var console = await RunAsync(Draft("/work/a.txt", "/work/b.txt"), "/diff");

        var diff = Assert.Single(console.Diffs);
        Assert.Contains("/work/a.txt", diff);
        Assert.Contains("/work/b.txt", diff);
    }

    [Fact]
    public async Task Shows_the_diff_for_one_file()
    {
        var draft = Draft("/work/a.txt", "/work/b.txt");

        var console = await RunAsync(draft, "/diff /work/a.txt");

        Assert.Equal(["/work/a.txt"], draft.Diffed);
        Assert.DoesNotContain("/work/b.txt", Assert.Single(console.Diffs));
    }

    [Fact]
    public async Task Says_so_when_nothing_is_staged()
    {
        var console = await RunAsync(new RecordingWorkspaceDraft(), "/diff");

        Assert.Contains("nothing staged", console.Notices[0]);
        Assert.Empty(console.Diffs);
    }

    [Fact]
    public async Task Reports_a_path_that_is_not_staged()
    {
        var console = await RunAsync(Draft("/work/a.txt"), "/diff /work/other.txt");

        Assert.Contains(console.Errors, e => e.Contains("nothing staged for '/work/other.txt'"));
    }

    [Fact]
    public async Task Accepting_applies_everything_by_default()
    {
        var draft = Draft("/work/a.txt", "/work/b.txt");

        var console = await RunAsync(draft, "/accept");

        Assert.Equal([null], draft.Accepted);
        Assert.Contains(console.Notices, n => n.Contains("applied 2 files"));
    }

    [Fact]
    public async Task Accepting_can_be_narrowed_to_one_file()
    {
        var draft = Draft("/work/a.txt", "/work/b.txt");

        var console = await RunAsync(draft, "/accept /work/a.txt");

        Assert.Equal(["/work/a.txt"], draft.Accepted);
        Assert.Contains(console.Notices, n => n.Contains("applied 1 file to the project"));
    }

    [Fact]
    public async Task A_conflict_is_reported_as_a_file_left_alone()
    {
        var draft = Draft("/work/a.txt");
        var conflicting = new RecordingWorkspaceDraft { Conflicts = ["/work/a.txt"] };
        conflicting.Changes.AddRange(draft.Changes);

        var console = await RunAsync(conflicting, "/accept");

        Assert.Contains(console.Errors, e =>
            e.Contains("/work/a.txt") && e.Contains("changed since the agent read it"));
    }

    [Fact]
    public async Task A_conflict_says_how_to_look_at_it_again()
    {
        var draft = new RecordingWorkspaceDraft { Conflicts = ["/work/a.txt"] };
        draft.Changes.Add(Change("/work/a.txt"));

        var console = await RunAsync(draft, "/accept");

        Assert.Contains(console.Errors, e => e.Contains("/diff /work/a.txt"));
    }

    [Fact]
    public async Task Says_so_when_there_is_nothing_to_accept()
    {
        var console = await RunAsync(new RecordingWorkspaceDraft(), "/accept");

        Assert.Contains("nothing staged to accept.", console.Notices);
    }

    [Fact]
    public async Task Reports_a_failure_to_apply()
    {
        var draft = new RecordingWorkspaceDraft { OnAccept = new IOException("disk is full") };
        draft.Changes.Add(Change("/work/a.txt"));

        var console = await RunAsync(draft, "/accept");

        Assert.Contains(console.Errors, e => e.Contains("disk is full"));
    }

    [Fact]
    public async Task Rejecting_discards_everything_and_says_the_project_is_untouched()
    {
        var draft = Draft("/work/a.txt", "/work/b.txt");

        var console = await RunAsync(draft, "/reject");

        Assert.Contains(console.Notices, n => n.Contains("discarded 2 changes"));
        Assert.Contains(console.Notices, n => n.Contains("never touched"));
    }

    [Fact]
    public async Task Rejecting_can_be_narrowed_to_one_file()
    {
        var draft = Draft("/work/a.txt", "/work/b.txt");

        await RunAsync(draft, "/reject /work/a.txt");

        Assert.Equal(["/work/b.txt"], draft.Changes.Select(c => c.Path));
    }

    [Fact]
    public async Task Rejecting_nothing_says_so()
    {
        var console = await RunAsync(new RecordingWorkspaceDraft(), "/reject");

        Assert.Contains("nothing staged to discard.", console.Notices);
    }

    [Fact]
    public async Task A_turn_that_stages_changes_says_so_unprompted()
    {
        // The agent reports editing a file, nothing appears on disk, and without this the
        // review step reads as a bug.
        var console = await RunAsync(Draft("/work/a.txt", "/work/b.txt"), "make a change");

        Assert.Contains(console.Notices, n =>
            n.Contains("2 files changed in the working copy") && n.Contains("/accept"));
    }

    [Fact]
    public async Task A_turn_that_stages_one_change_says_file_not_files()
    {
        var console = await RunAsync(Draft("/work/a.txt"), "make a change");

        Assert.Contains(console.Notices, n => n.Contains("1 file changed"));
    }

    [Fact]
    public async Task A_turn_that_changes_nothing_says_nothing()
    {
        var console = await RunAsync(new RecordingWorkspaceDraft(), "just answer me");

        Assert.DoesNotContain(console.Notices, n => n.Contains("working copy"));
    }

    [Fact]
    public async Task Says_so_when_the_working_copy_is_not_enabled()
    {
        var console = await RunAsync(null, "/diff", "/accept", "/reject");

        Assert.Equal(3, console.Notices.Count(n => n.Contains("working copy isn't enabled")));
    }

    [Fact]
    public async Task Offers_all_three_commands_in_help()
    {
        var console = await RunAsync(new RecordingWorkspaceDraft(), "/help");

        Assert.Contains(console.Notices, n => n.Contains("/diff"));
        Assert.Contains(console.Notices, n => n.Contains("/accept"));
        Assert.Contains(console.Notices, n => n.Contains("/reject"));
    }
}
