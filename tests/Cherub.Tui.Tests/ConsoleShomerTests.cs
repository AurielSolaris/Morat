using Cherub.Shomer;

namespace Cherub.Tui.Tests;

public class ConsoleShomerTests
{
    private static ShomerRequest Write(string? preview = "+ hello") =>
        new("fs_write", ToolRisk.Mutating, "/work/notes.md", preview);

    private static async Task<ShomerVerdict> AskAsync(RecordingConsole console, ShomerRequest? request = null) =>
        await new ConsoleShomer(console).AskAsync(request ?? Write());

    [Fact]
    public async Task Allows_once_on_the_first_answer()
    {
        var console = new RecordingConsole();
        console.Picks.Enqueue(0);

        Assert.Equal(ShomerVerdict.Allow, await AskAsync(console));
    }

    [Fact]
    public async Task Allows_always_on_the_second_answer()
    {
        var console = new RecordingConsole();
        console.Picks.Enqueue(1);

        Assert.Equal(ShomerVerdict.AllowAlways, await AskAsync(console));
    }

    [Fact]
    public async Task Denies_on_the_third_answer()
    {
        var console = new RecordingConsole();
        console.Picks.Enqueue(2);

        Assert.Equal(ShomerVerdict.Deny, await AskAsync(console));
    }

    [Fact]
    public async Task Denies_when_nobody_answers()
    {
        // The load-bearing case: an unattended terminal must not become an approval.
        Assert.Equal(ShomerVerdict.Deny, await AskAsync(new RecordingConsole()));
    }

    [Fact]
    public async Task Denies_an_answer_outside_the_offered_choices()
    {
        var console = new RecordingConsole();
        console.Picks.Enqueue(9);

        Assert.Equal(ShomerVerdict.Deny, await AskAsync(console));
    }

    [Fact]
    public async Task Waits_the_default_patience_before_declining()
    {
        var console = new RecordingConsole();

        await AskAsync(console);

        Assert.Equal(ConsoleShomer.DefaultPatience, console.Decisions[0].Timeout);
    }

    [Fact]
    public async Task Honours_a_configured_patience()
    {
        var console = new RecordingConsole();

        await new ConsoleShomer(console, TimeSpan.FromSeconds(5)).AskAsync(Write());

        Assert.Equal(TimeSpan.FromSeconds(5), console.Decisions[0].Timeout);
    }

    [Fact]
    public async Task Names_the_tool_and_target_in_the_title()
    {
        var console = new RecordingConsole();

        await AskAsync(console);

        Assert.Equal("fs_write wants to change /work/notes.md", console.Decisions[0].Title);
    }

    [Fact]
    public async Task Says_run_rather_than_change_for_execution()
    {
        var console = new RecordingConsole();

        await AskAsync(console, new ShomerRequest("shell_run", ToolRisk.Executing, "git status"));

        Assert.Equal("shell_run wants to run git status", console.Decisions[0].Title);
    }

    [Fact]
    public async Task Shows_the_preview_as_the_body()
    {
        var console = new RecordingConsole();

        await AskAsync(console);

        Assert.Equal("+ hello", console.Decisions[0].Body);
    }

    [Fact]
    public async Task Says_so_when_a_tool_offers_no_preview()
    {
        var console = new RecordingConsole();

        await AskAsync(console, Write(preview: null));

        Assert.Contains("no preview", console.Decisions[0].Body);
    }

    [Fact]
    public async Task Names_the_grant_key_in_the_always_option()
    {
        var console = new RecordingConsole();

        await AskAsync(console, new ShomerRequest(
            "shell_run", ToolRisk.Executing, "git status", GrantKey: "shell_run:git"));

        // The operator must be able to see how wide "always" actually is before choosing it.
        Assert.Contains("shell_run:git", console.Decisions[0].Choices[1]);
    }

    [Fact]
    public async Task Offers_exactly_three_answers()
    {
        var console = new RecordingConsole();

        await AskAsync(console);

        Assert.Equal(3, console.Decisions[0].Choices.Count);
    }
}
