using Cherub.Config;
using Cherub.Core.Conversation;
using Cherub.Core.Tools;
using Cherub.Shomer;
using Cherub.Tools.Http;
using Cherub.Vfs;

namespace Cherub.Cli.Tests;

public class KelimTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("cherub-kelim-");

    public void Dispose() => _root.Delete(recursive: true);

    private static SettingsResolver Settings(params (string Key, string Value)[] values)
    {
        var env = new EnvConfig(
            values.ToDictionary(v => v.Key, v => v.Value, StringComparer.Ordinal), "hash");

        // Ignore the real process environment so a developer's own CHERUB_* variables cannot
        // change what this test sees.
        return new SettingsResolver(env, _ => null);
    }

    private static SettingsResolver Unstaged(params (string Key, string Value)[] values) =>
        Settings([("CHERUB_STAGED", "false"), .. values]);

    private (ToolRegistry Tools, ZikaronFileSystem Journal, DemutFileSystem? Draft) Assemble(
        SettingsResolver settings,
        IShomer? shomer = null,
        ShomerPolicy? policy = null)
    {
        using var fetcher = new HttpFetcher(new HttpFetchOptions());

        return Kelim.Assemble(
            settings,
            fetcher,
            shomer ?? SealedGate.Instance,
            policy ?? new ShomerPolicy(),
            new VfsMountTable(VfsMount.ForCurrentOs("work", _root.FullName)));
    }

    private static ToolInvocation Call(string name) =>
        ToolInvocation.FromJson(
            "call-1",
            name,
            """{ "path": "/work/a.txt", "content": "x", "siman": "abc", "expect": "a", "replacement": "b", "command": "ls" }""");

    [Fact]
    public void Offers_the_read_only_and_file_tools_by_default()
    {
        var belt = Assemble(Settings());

        Assert.Equal(
            ["http_fetch", "fs_list", "fs_glob", "fs_grep", "fs_read", "fs_edit", "fs_write"],
            belt.Tools.Schemas.Select(s => s.Name));
    }

    [Fact]
    public void Leaves_shell_execution_out_unless_it_is_asked_for()
    {
        Assert.DoesNotContain("shell_run", Assemble(Settings()).Tools.Schemas.Select(s => s.Name));
    }

    [Fact]
    public void Offers_shell_execution_when_it_is_turned_on()
    {
        var belt = Assemble(Settings(("CHERUB_SHELL", "true")));

        Assert.Contains("shell_run", belt.Tools.Schemas.Select(s => s.Name));
    }

    [Fact]
    public void Gives_the_agent_a_working_copy_by_default()
    {
        Assert.NotNull(Assemble(Settings()).Draft);
    }

    [Fact]
    public void Writes_straight_through_when_staging_is_turned_off()
    {
        Assert.Null(Assemble(Unstaged()).Draft);
    }

    [Fact]
    public async Task A_staged_write_does_not_reach_the_project()
    {
        var belt = Assemble(Settings());
        Assert.True(belt.Tools.TryGet("fs_write", out var write));

        var outcome = await write.InvokeAsync(Call("fs_write"));

        Assert.False(outcome.IsError);
        Assert.False(File.Exists(Path.Combine(_root.FullName, "a.txt")));
        Assert.Equal(1, belt.Draft!.Stage.Count);
    }

    [Fact]
    public async Task A_staged_write_is_not_put_to_the_watchman()
    {
        // The gate is sealed. If writes were still warded this would be refused — but staging a
        // change harms nothing, and the accept step is where consent belongs.
        var belt = Assemble(Settings(), SealedGate.Instance);
        Assert.True(belt.Tools.TryGet("fs_write", out var write));

        Assert.False((await write.InvokeAsync(Call("fs_write"))).IsError);
    }

    [Fact]
    public async Task Accepting_a_staged_change_journals_it_so_undo_still_works()
    {
        var belt = Assemble(Settings());
        Assert.True(belt.Tools.TryGet("fs_write", out var write));
        await write.InvokeAsync(Call("fs_write"));

        await Kiyum.ApplyAsync(belt.Draft!);

        // The journal sits below the working copy precisely so this holds.
        Assert.Equal("created /work/a.txt", Assert.Single(belt.Journal.Ledger.Entries).Summary);
    }

    [Fact]
    public async Task Wards_the_file_tools_when_there_is_no_working_copy()
    {
        var belt = Assemble(Unstaged());

        foreach (var name in new[] { "fs_edit", "fs_write" })
        {
            Assert.True(belt.Tools.TryGet(name, out var tool));

            var outcome = await tool.InvokeAsync(Call(name));

            Assert.True(outcome.IsError);
            Assert.Contains("Denied by the operator", outcome.Content);
        }
    }

    [Fact]
    public async Task Wards_shell_execution_in_either_mode()
    {
        foreach (var settings in new[] { Settings(("CHERUB_SHELL", "true")), Unstaged(("CHERUB_SHELL", "true")) })
        {
            var belt = Assemble(settings);
            Assert.True(belt.Tools.TryGet("shell_run", out var shell));

            var outcome = await shell.InvokeAsync(Call("shell_run"));

            Assert.True(outcome.IsError);
            Assert.Contains("Denied by the operator", outcome.Content);
        }
    }

    [Fact]
    public async Task Warns_that_a_command_will_not_see_staged_changes()
    {
        var belt = Assemble(Settings(("CHERUB_SHELL", "true")));
        Assert.True(belt.Tools.TryGet("fs_write", out var write));
        await write.InvokeAsync(Call("fs_write"));
        Assert.True(belt.Tools.TryGet("shell_run", out var shell));

        var request = ((IWarded)shell).Describe(Call("shell_run"));

        Assert.Contains("will not see them", request!.Preview);
    }

    [Fact]
    public void Says_nothing_about_staging_when_nothing_is_staged()
    {
        var belt = Assemble(Settings(("CHERUB_SHELL", "true")));
        Assert.True(belt.Tools.TryGet("shell_run", out var shell));

        var request = ((IWarded)shell).Describe(Call("shell_run"));

        Assert.DoesNotContain("staged", request!.Preview);
    }

    [Fact]
    public async Task Reads_see_the_working_copy_rather_than_the_project()
    {
        File.WriteAllText(Path.Combine(_root.FullName, "a.txt"), "on disk");
        var belt = Assemble(Settings());
        Assert.True(belt.Tools.TryGet("fs_write", out var write));
        await write.InvokeAsync(Call("fs_write"));
        Assert.True(belt.Tools.TryGet("fs_read", out var read));

        var outcome = await read.InvokeAsync(
            ToolInvocation.FromJson("call-2", "fs_read", """{ "path": "/work/a.txt" }"""));

        Assert.StartsWith("x", outcome.Content);
    }

    [Fact]
    public async Task Search_sees_the_working_copy_too()
    {
        var belt = Assemble(Settings());
        Assert.True(belt.Tools.TryGet("fs_write", out var write));
        await write.InvokeAsync(Call("fs_write"));
        Assert.True(belt.Tools.TryGet("fs_glob", out var glob));

        var outcome = await glob.InvokeAsync(
            ToolInvocation.FromJson("call-2", "fs_glob", """{ "pattern": "*.txt" }"""));

        Assert.Contains("/work/a.txt", outcome.Content);
    }

    [Fact]
    public async Task Leaves_the_reading_tools_ungated()
    {
        var belt = Assemble(Settings());
        Assert.True(belt.Tools.TryGet("fs_list", out var list));

        var outcome = await list.InvokeAsync(
            ToolInvocation.FromJson("call-1", "fs_list", """{ "path": "/work" }"""));

        Assert.False(outcome.IsError);
    }

    [Fact]
    public async Task An_allow_always_recorded_in_config_silences_the_prompt()
    {
        var belt = Assemble(Unstaged(), SealedGate.Instance, new ShomerPolicy("fs_write"));
        Assert.True(belt.Tools.TryGet("fs_write", out var write));

        Assert.False((await write.InvokeAsync(Call("fs_write"))).IsError);
    }
}
