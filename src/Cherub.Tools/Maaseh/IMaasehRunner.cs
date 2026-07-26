namespace Cherub.Tools.Maaseh;

/// <summary>
/// Runs a command on the host (Hebrew <i>ma'aseh</i>, a deed). Behind an interface so the tool
/// can be tested without spawning processes, and so a sandboxed or remote implementation can be
/// dropped in later without touching anything above it.
/// </summary>
public interface IMaasehRunner
{
    Task<MaasehResult> RunAsync(MaasehRequest request, CancellationToken cancellationToken = default);
}
