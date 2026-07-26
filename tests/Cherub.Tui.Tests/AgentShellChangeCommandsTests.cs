using Cherub.Core.Abstractions;
using Cherub.Core.Agents;
using Cherub.Core.Conversation;
using Cherub.Core.Tools;

namespace Cherub.Tui.Tests;

public class AgentShellChangeCommandsTests
{
    private sealed class QuietModel : IAgentModel
    {
        public Task<ModelTurn> CompleteAsync(AgentRequest request, CancellationToken cancellationToken = default) =>
            Task.FromResult(ModelTurn.OfText("ok"));
    }

    private static ChangeSummary Change(int number, string description) =>
        new(number, description, DateTimeOffset.UtcNow);

    private static async Task<RecordingConsole> RunAsync(RecordingChangeLedger? ledger, params string[] input)
    {
        var console = new RecordingConsole([.. input, "/exit"]);
        var shell = new AgentShell(
            new Agent(new QuietModel(), new ToolRegistry()), console, "ollama", changes: ledger);

        await shell.RunAsync();
        return console;
    }

    [Fact]
    public async Task Lists_what_the_agent_changed()
    {
        var ledger = new RecordingChangeLedger();
        ledger.Changes.Add(Change(1, "overwrote /work/a.txt"));

        var console = await RunAsync(ledger, "/changes");

        Assert.Contains(console.Notices, n => n.Contains("overwrote /work/a.txt"));
    }

    [Fact]
    public async Task Says_when_nothing_has_been_changed()
    {
        var console = await RunAsync(new RecordingChangeLedger(), "/changes");

        Assert.Contains("nothing has been changed this session.", console.Notices);
    }

    [Fact]
    public async Task Undoes_the_most_recent_change_by_default()
    {
        var ledger = new RecordingChangeLedger();
        ledger.Changes.Add(Change(1, "created /work/a.txt"));
        ledger.Changes.Add(Change(2, "overwrote /work/b.txt"));

        var console = await RunAsync(ledger, "/undo");

        Assert.Equal([null], ledger.Undone);
        Assert.Contains("undid 2: overwrote /work/b.txt", console.Notices);
    }

    [Fact]
    public async Task Undoes_a_numbered_change()
    {
        var ledger = new RecordingChangeLedger();
        ledger.Changes.Add(Change(1, "created /work/a.txt"));
        ledger.Changes.Add(Change(2, "overwrote /work/b.txt"));

        var console = await RunAsync(ledger, "/undo 1");

        Assert.Equal([1], ledger.Undone);
        Assert.Contains("undid 1: created /work/a.txt", console.Notices);
    }

    [Fact]
    public async Task Says_when_there_is_nothing_to_undo()
    {
        var console = await RunAsync(new RecordingChangeLedger(), "/undo");

        Assert.Contains("nothing to undo.", console.Notices);
    }

    [Fact]
    public async Task Says_when_the_numbered_change_is_gone()
    {
        var console = await RunAsync(new RecordingChangeLedger(), "/undo 7");

        Assert.Contains(console.Notices, n => n.Contains("no change numbered 7"));
    }

    [Fact]
    public async Task Rejects_an_argument_that_is_not_a_number()
    {
        var ledger = new RecordingChangeLedger();

        var console = await RunAsync(ledger, "/undo last");

        Assert.Contains(console.Errors, e => e.Contains("not a change number"));
        Assert.Empty(ledger.Undone);
    }

    [Fact]
    public async Task Says_the_change_is_still_in_place_when_undo_fails()
    {
        // The operator is about to walk away believing the file is back as it was.
        var ledger = new RecordingChangeLedger { OnUndo = new InvalidOperationException("disk is full") };
        ledger.Changes.Add(Change(1, "overwrote /work/a.txt"));

        var console = await RunAsync(ledger, "/undo");

        Assert.Contains(console.Errors, e => e.Contains("disk is full") && e.Contains("still in place"));
    }

    [Fact]
    public async Task Says_so_when_no_journal_is_wired_up()
    {
        var console = await RunAsync(null, "/changes", "/undo");

        Assert.Equal(2, console.Notices.Count(n => n == "the change journal isn't enabled."));
    }

    [Fact]
    public async Task Offers_both_commands_in_help()
    {
        var console = await RunAsync(new RecordingChangeLedger(), "/help");

        Assert.Contains(console.Notices, n => n.Contains("/undo"));
        Assert.Contains(console.Notices, n => n.Contains("/changes"));
    }
}
