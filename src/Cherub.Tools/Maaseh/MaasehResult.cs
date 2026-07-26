namespace Cherub.Tools.Maaseh;

/// <summary>
/// What a command did. Output has already been passed through the redactor, so these strings are
/// safe to put in front of the model.
/// </summary>
/// <param name="ExitCode">The process exit code, or -1 when it was killed before it could set one.</param>
/// <param name="TimedOut">True when the command was killed for running past its budget.</param>
/// <param name="Truncated">True when either stream was longer than the cap.</param>
public sealed record MaasehResult(
    int ExitCode,
    string Output,
    string Error,
    bool TimedOut,
    bool Truncated)
{
    public bool Succeeded => ExitCode == 0 && !TimedOut;
}
