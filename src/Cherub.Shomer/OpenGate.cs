namespace Cherub.Shomer;

/// <summary>
/// Permits everything it is asked, without recording standing grants. This is the operator
/// explicitly choosing to run unattended; it is never a default, and nothing selects it on the
/// user's behalf.
/// </summary>
public sealed class OpenGate : IShomer
{
    public static readonly OpenGate Instance = new();

    public Task<ShomerVerdict> AskAsync(
        ShomerRequest request,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(ShomerVerdict.Allow);
}
