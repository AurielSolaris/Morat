using System.Runtime.InteropServices;

namespace Cherub.Tools.Maaseh;

/// <summary>How commands are run and how far they are allowed to go.</summary>
public sealed record MaasehOptions
{
    /// <summary>
    /// The shell used to interpret a command line. Defaults to <c>cmd.exe</c> on Windows and
    /// <c>/bin/sh</c> elsewhere — the two that are always present. Point it at pwsh or bash if
    /// the project needs one, but note the agent will then be writing for that shell.
    /// </summary>
    public string Shell { get; init; } =
        RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "cmd.exe" : "/bin/sh";

    /// <summary>The flag that makes the shell read the command from the next argument.</summary>
    public string ShellArgument { get; init; } =
        RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "/c" : "-c";

    /// <summary>How long a command may run before it is killed. Default 60 seconds.</summary>
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(60);

    /// <summary>
    /// Characters of output kept from each stream. A build log is megabytes and the transcript
    /// is the scarcest thing in the system. Default 20,000 — a few hundred lines.
    /// </summary>
    public int MaxOutputChars { get; init; } = 20_000;

    public static readonly MaasehOptions Default = new();
}
