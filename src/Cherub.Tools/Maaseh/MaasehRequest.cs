namespace Cherub.Tools.Maaseh;

/// <summary>
/// A command to run and where to run it. <paramref name="Mount"/> names a virtual mount, not a
/// host directory — the runner resolves it, so nothing above this layer handles a real path.
/// </summary>
public sealed record MaasehRequest(string Command, string Mount, TimeSpan? Timeout = null);
