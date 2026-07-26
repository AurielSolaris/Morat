using System.Runtime.InteropServices;
using Cherub.Tools.Maaseh;
using Cherub.Vfs;

namespace Cherub.Tools.Tests.Maaseh;

public class MaasehRunnerTests : IDisposable
{
    private static readonly bool OnWindows = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);

    private readonly string _root = Directory.CreateTempSubdirectory("cherub-maaseh-").FullName;

    public void Dispose()
    {
        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
            // A locked file on a test agent must not fail the run.
        }
    }

    private MaasehRunner Runner(MaasehOptions? options = null) =>
        new(new VfsMountTable(VfsMount.ForCurrentOs("work", _root)), options);

    /// <summary>The same intent written for whichever shell the host actually has.</summary>
    private static string Echo(string text) => OnWindows ? $"echo {text}" : $"echo '{text}'";

    private static string PrintWorkingDirectory => OnWindows ? "cd" : "pwd";

    private static string FailWith(int code) => OnWindows ? $"exit /b {code}" : $"exit {code}";

    private static string ToStderr(string text) =>
        OnWindows ? $"echo {text} 1>&2" : $"echo '{text}' 1>&2";

    private static string SleepFor(int seconds) =>
        OnWindows ? $"ping -n {seconds + 1} 127.0.0.1 > nul" : $"sleep {seconds}";

    [Fact]
    public async Task Runs_a_command_and_captures_its_output()
    {
        var result = await Runner().RunAsync(new MaasehRequest(Echo("hello"), "work"));

        Assert.True(result.Succeeded);
        Assert.Contains("hello", result.Output);
    }

    [Fact]
    public async Task Reports_the_exit_code_of_a_failing_command()
    {
        var result = await Runner().RunAsync(new MaasehRequest(FailWith(3), "work"));

        Assert.Equal(3, result.ExitCode);
        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task Captures_standard_error_separately()
    {
        var result = await Runner().RunAsync(new MaasehRequest(ToStderr("bad"), "work"));

        Assert.Contains("bad", result.Error);
        Assert.DoesNotContain("bad", result.Output);
    }

    [Fact]
    public async Task Runs_inside_the_named_mount()
    {
        var result = await Runner().RunAsync(new MaasehRequest(PrintWorkingDirectory, "work"));

        // The host path is concealed on the way out, which is exactly what makes this readable.
        Assert.Contains("/work", result.Output);
    }

    [Fact]
    public async Task Conceals_the_host_root_from_output()
    {
        var result = await Runner().RunAsync(new MaasehRequest(PrintWorkingDirectory, "work"));

        Assert.DoesNotContain(_root, result.Output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Defaults_to_the_first_mount_when_none_is_named()
    {
        var result = await Runner().RunAsync(new MaasehRequest(PrintWorkingDirectory, string.Empty));

        Assert.Contains("/work", result.Output);
    }

    [Fact]
    public async Task Rejects_a_mount_that_does_not_exist()
    {
        await Assert.ThrowsAsync<VfsException>(
            () => Runner().RunAsync(new MaasehRequest(Echo("x"), "nowhere")));
    }

    [Fact]
    public async Task Rejects_an_empty_command()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => Runner().RunAsync(new MaasehRequest("   ", "work")));
    }

    [Fact]
    public async Task Truncates_output_past_the_cap()
    {
        var runner = Runner(new MaasehOptions { MaxOutputChars = 8 });

        var result = await runner.RunAsync(new MaasehRequest(Echo("aaaaaaaaaaaaaaaaaaaa"), "work"));

        Assert.True(result.Truncated);
        Assert.Equal(8, result.Output.Length);
    }

    [Fact]
    public async Task Kills_a_command_that_runs_past_its_budget()
    {
        var result = await Runner().RunAsync(
            new MaasehRequest(SleepFor(30), "work", TimeSpan.FromMilliseconds(300)));

        Assert.True(result.TimedOut);
        Assert.Equal(-1, result.ExitCode);
    }

    [Fact]
    public async Task A_per_request_timeout_overrides_the_default()
    {
        var runner = Runner(new MaasehOptions { Timeout = TimeSpan.FromMilliseconds(50) });

        var result = await runner.RunAsync(new MaasehRequest(Echo("quick"), "work", TimeSpan.FromSeconds(30)));

        Assert.False(result.TimedOut);
    }

    [Fact]
    public async Task Does_not_hang_on_a_command_that_reads_stdin()
    {
        // stdin is closed at once, so a prompt reads end-of-input instead of waiting forever.
        var read = OnWindows ? "set /p answer=" : "read answer";

        var result = await Runner().RunAsync(new MaasehRequest(read, "work", TimeSpan.FromSeconds(10)));

        Assert.False(result.TimedOut);
    }

    [Fact]
    public async Task Propagates_operator_cancellation_rather_than_reporting_a_timeout()
    {
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Runner().RunAsync(new MaasehRequest(SleepFor(30), "work"), cancelled.Token));
    }
}
