namespace Cherub.Shomer;

/// <summary>
/// Refuses everything it is asked. The default when no one is at the keyboard: a run that cannot
/// obtain consent must not proceed as though it had it. Reads are unaffected — they never reach
/// the watchman.
/// </summary>
public sealed class SealedGate : IShomer
{
    public static readonly SealedGate Instance = new();

    public Task<ShomerVerdict> AskAsync(
        ShomerRequest request,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(ShomerVerdict.Deny);
}
