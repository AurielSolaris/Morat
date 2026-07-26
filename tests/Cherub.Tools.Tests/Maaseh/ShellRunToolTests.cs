using Cherub.Core.Conversation;
using Cherub.Shomer;
using Cherub.Tools.Maaseh;
using Cherub.Vfs;

namespace Cherub.Tools.Tests.Maaseh;

public class ShellRunToolTests
{
    private static ToolInvocation Call(string argumentsJson) =>
        ToolInvocation.FromJson("call-1", ShellRunTool.ToolName, argumentsJson);

    private static MaasehResult Result(
        int exit = 0,
        string output = "",
        string error = "",
        bool timedOut = false,
        bool truncated = false) =>
        new(exit, output, error, timedOut, truncated);

    [Fact]
    public void Declares_command_as_the_only_required_argument()
    {
        var tool = new ShellRunTool(new StubMaasehRunner());

        Assert.Equal("shell_run", tool.Schema.Name);
        Assert.Equal(["command"], tool.Schema.Required);
    }

    [Fact]
    public async Task Passes_the_command_through_to_the_runner()
    {
        var runner = new StubMaasehRunner();

        await new ShellRunTool(runner).InvokeAsync(Call("""{ "command": "git status" }"""));

        Assert.Equal("git status", Assert.Single(runner.Requests).Command);
    }

    [Fact]
    public async Task Reports_the_exit_code_first()
    {
        var tool = new ShellRunTool(new StubMaasehRunner(Result(exit: 2, output: "boom")));

        var outcome = await tool.InvokeAsync(Call("""{ "command": "build" }"""));

        Assert.StartsWith("exit 2", outcome.Content);
    }

    [Fact]
    public async Task A_failing_command_is_not_a_failing_tool_call()
    {
        // The tool did its job. Reporting it as a tool error hides the output that explains why.
        var tool = new ShellRunTool(new StubMaasehRunner(Result(exit: 1, error: "no such target")));

        var outcome = await tool.InvokeAsync(Call("""{ "command": "make nope" }"""));

        Assert.False(outcome.IsError);
        Assert.Contains("no such target", outcome.Content);
    }

    [Fact]
    public async Task Labels_standard_error()
    {
        var tool = new ShellRunTool(new StubMaasehRunner(Result(output: "out", error: "err")));

        var outcome = await tool.InvokeAsync(Call("""{ "command": "x" }"""));

        Assert.Contains("--- stderr ---", outcome.Content);
    }

    [Fact]
    public async Task Says_so_when_a_command_printed_nothing()
    {
        var tool = new ShellRunTool(new StubMaasehRunner(Result()));

        var outcome = await tool.InvokeAsync(Call("""{ "command": "true" }"""));

        Assert.Contains("(no output)", outcome.Content);
    }

    [Fact]
    public async Task Says_so_when_a_command_was_killed()
    {
        var tool = new ShellRunTool(new StubMaasehRunner(Result(exit: -1, timedOut: true)));

        var outcome = await tool.InvokeAsync(Call("""{ "command": "sleep 900" }"""));

        Assert.Contains("timed out and was killed", outcome.Content);
    }

    [Fact]
    public async Task Says_so_when_output_was_truncated()
    {
        var tool = new ShellRunTool(new StubMaasehRunner(Result(output: "a", truncated: true)));

        var outcome = await tool.InvokeAsync(Call("""{ "command": "build" }"""));

        Assert.Contains("truncated", outcome.Content);
    }

    [Fact]
    public async Task Forwards_a_requested_timeout()
    {
        var runner = new StubMaasehRunner();

        await new ShellRunTool(runner).InvokeAsync(Call("""{ "command": "x", "timeoutSeconds": 5 }"""));

        Assert.Equal(TimeSpan.FromSeconds(5), runner.Requests[0].Timeout);
    }

    [Fact]
    public async Task Ignores_a_nonsense_timeout()
    {
        var runner = new StubMaasehRunner();

        await new ShellRunTool(runner).InvokeAsync(Call("""{ "command": "x", "timeoutSeconds": -4 }"""));

        Assert.Null(runner.Requests[0].Timeout);
    }

    [Fact]
    public async Task Requires_a_command()
    {
        var outcome = await new ShellRunTool(new StubMaasehRunner()).InvokeAsync(Call("{}"));

        Assert.True(outcome.IsError);
        Assert.Contains("command", outcome.Content);
    }

    [Fact]
    public async Task Reports_a_bad_mount_without_leaking_the_host_path()
    {
        var runner = new StubMaasehRunner { OnRun = new VfsException("'/nowhere' is not a mount.") };

        var outcome = await new ShellRunTool(runner).InvokeAsync(Call("""{ "command": "x" }"""));

        Assert.True(outcome.IsError);
        Assert.DoesNotContain("C:", outcome.Content);
    }

    [Fact]
    public void Describes_itself_to_the_watchman_as_an_executing_call()
    {
        var tool = new ShellRunTool(new StubMaasehRunner());

        var request = tool.Describe(Call("""{ "command": "git status" }"""));

        Assert.Equal(ToolRisk.Executing, request!.Risk);
        Assert.Equal("git status", request.Target);
    }

    [Fact]
    public void Files_a_standing_grant_under_the_program_rather_than_the_tool()
    {
        var tool = new ShellRunTool(new StubMaasehRunner());

        var git = tool.Describe(Call("""{ "command": "git status" }"""));
        var remove = tool.Describe(Call("""{ "command": "rm -rf build" }"""));

        // Saying yes to git forever must not have said yes to rm forever.
        Assert.Equal("shell_run:git", git!.Key);
        Assert.Equal("shell_run:rm", remove!.Key);
    }

    [Fact]
    public void Shows_the_operator_where_the_command_will_run()
    {
        var tool = new ShellRunTool(new StubMaasehRunner());

        var request = tool.Describe(Call("""{ "command": "ls", "mount": "docs" }"""));

        Assert.Contains("/docs", request!.Preview);
    }

    [Fact]
    public void Asks_for_no_consent_when_there_is_no_command()
    {
        Assert.Null(new ShellRunTool(new StubMaasehRunner()).Describe(Call("{}")));
    }

    [Theory]
    [InlineData("git status", "git")]
    [InlineData("  git   status  ", "git")]
    [InlineData("\"my tool\" --flag", "my tool")]
    [InlineData("ls", "ls")]
    [InlineData("./build.sh", "./build.sh")]
    public void Reads_the_program_out_of_a_command_line(string command, string expected)
    {
        Assert.Equal(expected, ShellRunTool.ProgramOf(command));
    }
}
