using Cherub.Tools.Maaseh;

namespace Cherub.Tools.Tests.Maaseh;

/// <summary>Answers with a scripted result and records what it was asked to run.</summary>
internal sealed class StubMaasehRunner : IMaasehRunner
{
    private readonly MaasehResult _result;

    public StubMaasehRunner(MaasehResult? result = null) =>
        _result = result ?? new MaasehResult(0, "ok", string.Empty, false, false);

    public List<MaasehRequest> Requests { get; } = [];

    /// <summary>Thrown instead of running, for the failure paths.</summary>
    public Exception? OnRun { get; init; }

    public Task<MaasehResult> RunAsync(MaasehRequest request, CancellationToken cancellationToken = default)
    {
        Requests.Add(request);

        return OnRun is not null ? throw OnRun : Task.FromResult(_result);
    }
}
