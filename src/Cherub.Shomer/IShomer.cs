namespace Cherub.Shomer;

/// <summary>
/// The watchman (Hebrew <i>shomer</i>, keeper). Asked before anything that changes the operator's
/// machine, and free to answer without a human present — a headless run answers by policy, an
/// interactive one by asking. Implementations must always return: never block forever, because a
/// stalled prompt is a hung agent.
/// </summary>
public interface IShomer
{
    Task<ShomerVerdict> AskAsync(ShomerRequest request, CancellationToken cancellationToken = default);
}
