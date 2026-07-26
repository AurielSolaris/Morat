using System.Buffers;
using System.Diagnostics;
using Cherub.Vfs;

namespace Cherub.Tools.Maaseh;

/// <summary>
/// Runs commands through the host's shell, in a mount's directory, with output capped and host
/// paths concealed on the way back. Nothing here decides whether a command *should* run — that
/// belongs to the watchman, and this type is deliberately incapable of asking.
/// </summary>
public sealed class MaasehRunner : IMaasehRunner
{
    private readonly VfsMountTable _mounts;
    private readonly Seter _seter;
    private readonly MaasehOptions _options;

    public MaasehRunner(VfsMountTable mounts, MaasehOptions? options = null)
    {
        _mounts = mounts ?? throw new ArgumentNullException(nameof(mounts));
        _seter = new Seter(mounts);
        _options = options ?? MaasehOptions.Default;
    }

    public async Task<MaasehResult> RunAsync(
        MaasehRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.Command))
        {
            throw new ArgumentException("A command is required.", nameof(request));
        }

        var start = new ProcessStartInfo(_options.Shell)
        {
            WorkingDirectory = HostDirectoryOf(request.Mount),
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        start.ArgumentList.Add(_options.ShellArgument);
        start.ArgumentList.Add(request.Command);

        using var process = Process.Start(start)
            ?? throw new VfsException($"Could not start '{_options.Shell}'.");

        // Close stdin at once. A command that prompts would otherwise wait on input no one is
        // there to give, and burn its whole timeout doing it.
        process.StandardInput.Close();

        using var budget = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        budget.CancelAfter(request.Timeout ?? _options.Timeout);

        var outTask = ReadCappedAsync(process.StandardOutput, budget.Token);
        var errTask = ReadCappedAsync(process.StandardError, budget.Token);
        var timedOut = false;

        try
        {
            await process.WaitForExitAsync(budget.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // The budget expired rather than the operator cancelling. Take the whole tree: a
            // shell that spawned a build leaves children holding the pipes open otherwise.
            timedOut = true;
            Kill(process);
        }

        var (output, outTruncated) = await Settle(outTask);
        var (error, errTruncated) = await Settle(errTask);

        return new MaasehResult(
            timedOut ? -1 : process.ExitCode,
            _seter.Conceal(output),
            _seter.Conceal(error),
            timedOut,
            outTruncated || errTruncated);
    }

    private string HostDirectoryOf(string mount)
    {
        var name = string.IsNullOrWhiteSpace(mount) ? _mounts.Mounts.First().Name : mount.Trim('/');
        return _mounts.FindFor(VirtualPath.Parse($"/{name}")).ToHostPath(VirtualPath.Parse($"/{name}"));
    }

    private static void Kill(Process process)
    {
        try
        {
            process.Kill(entireProcessTree: true);
        }
        catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException)
        {
            // It exited between the timeout firing and the kill landing. Nothing left to do.
        }
    }

    /// <summary>Awaits a stream read that may have been cancelled along with the process.</summary>
    private static async Task<(string Text, bool Truncated)> Settle(Task<(string, bool)> read)
    {
        try
        {
            return await read;
        }
        catch (OperationCanceledException)
        {
            return (string.Empty, false);
        }
    }

    /// <summary>
    /// Reads at most <see cref="MaasehOptions.MaxOutputChars"/>, then keeps draining without
    /// keeping anything. Draining matters: a process whose pipe fills blocks forever instead of
    /// exiting, so abandoning the read would turn every noisy command into a timeout.
    /// </summary>
    private async Task<(string Text, bool Truncated)> ReadCappedAsync(
        StreamReader reader,
        CancellationToken cancellationToken)
    {
        var buffer = ArrayPool<char>.Shared.Rent(8192);

        try
        {
            var kept = new System.Text.StringBuilder();
            var truncated = false;
            int read;

            while ((read = await reader.ReadAsync(buffer.AsMemory(), cancellationToken)) > 0)
            {
                var room = _options.MaxOutputChars - kept.Length;
                if (room <= 0)
                {
                    truncated = true;
                    continue;
                }

                kept.Append(buffer, 0, Math.Min(read, room));
                truncated |= read > room;
            }

            return (kept.ToString(), truncated);
        }
        finally
        {
            ArrayPool<char>.Shared.Return(buffer);
        }
    }
}
