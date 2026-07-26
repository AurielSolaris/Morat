using Cherub.Core.Abstractions;
using Cherub.Core.Conversation;
using Cherub.Core.Tools;

namespace Cherub.Shomer;

/// <summary>
/// Wraps a tool so the watchman is asked before it runs. The model sees no difference — the
/// schema passes straight through, so consent is a property of the host, never something the
/// agent can negotiate away by phrasing a call differently.
/// </summary>
public sealed class WardedTool : ITool, IWarded
{
    private readonly ITool _inner;
    private readonly IWarded _warded;
    private readonly IShomer _shomer;
    private readonly ShomerPolicy _policy;

    public WardedTool(ITool inner, IShomer shomer, ShomerPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(inner);

        // Fail at composition rather than mid-turn. A tool that cannot describe its own request
        // would otherwise have to be waved through or blocked outright, and both are wrong.
        _warded = inner as IWarded ?? throw new ArgumentException(
            $"'{inner.Schema.Name}' cannot be warded: it does not implement {nameof(IWarded)}.",
            nameof(inner));

        _inner = inner;
        _shomer = shomer ?? throw new ArgumentNullException(nameof(shomer));
        _policy = policy ?? throw new ArgumentNullException(nameof(policy));
    }

    public ToolSchema Schema => _inner.Schema;

    /// <summary>
    /// Passes the inner tool's description through, so wrapping a tool does not hide what it
    /// would ask for. Composition sites and tests can still see the request without invoking it.
    /// </summary>
    public ShomerRequest? Describe(ToolInvocation invocation) => _warded.Describe(invocation);

    public async Task<ToolOutcome> InvokeAsync(
        ToolInvocation invocation,
        CancellationToken cancellationToken = default)
    {
        var request = _warded.Describe(invocation);
        if (request is null || !_policy.NeedsConsent(request))
        {
            return await _inner.InvokeAsync(invocation, cancellationToken);
        }

        var verdict = await _shomer.AskAsync(request, cancellationToken);
        if (verdict == ShomerVerdict.Deny)
        {
            // Say who refused and why the model should stop. Left vaguer, models read a denial
            // as a transient failure and spend the rest of the budget retrying it.
            return ToolOutcome.Error(
                invocation.Id,
                $"Denied by the operator: '{request.ToolName}' on {request.Target} was not permitted. "
                + "Do not retry it — explain what you wanted to do and ask how to proceed.");
        }

        if (verdict == ShomerVerdict.AllowAlways)
        {
            _policy.Grant(request.Key);
        }

        return await _inner.InvokeAsync(invocation, cancellationToken);
    }
}
