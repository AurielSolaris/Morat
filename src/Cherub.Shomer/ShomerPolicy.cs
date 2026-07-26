namespace Cherub.Shomer;

/// <summary>
/// What the watchman already knows: which risks need asking about, and which keys the operator
/// has already waved through for this session. Standing grants live here and nowhere else, so
/// "always allow" survives exactly as long as the process and not one turn longer — a session
/// that ends is a session whose permissions are gone.
/// </summary>
public sealed class ShomerPolicy
{
    private readonly Lock _gate = new();
    private readonly HashSet<string> _standing;

    /// <param name="standingGrants">
    /// Keys granted before the session starts — from config, or from a flag the operator passed.
    /// </param>
    public ShomerPolicy(params IEnumerable<string> standingGrants) =>
        _standing = new HashSet<string>(standingGrants, StringComparer.Ordinal);

    /// <summary>Keys currently waved through, ordered for a stable display.</summary>
    public IReadOnlyList<string> Grants
    {
        get
        {
            lock (_gate)
            {
                var grants = new List<string>(_standing);
                grants.Sort(StringComparer.Ordinal);
                return grants;
            }
        }
    }

    /// <summary>
    /// True when this call must be put to the operator. Reads never are; anything already
    /// granted no longer is.
    /// </summary>
    public bool NeedsConsent(ShomerRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.Risk == ToolRisk.ReadOnly)
        {
            return false;
        }

        lock (_gate)
        {
            return !_standing.Contains(request.Key);
        }
    }

    /// <summary>Records an "always allow". Repeating a grant is a no-op.</summary>
    public void Grant(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        lock (_gate)
        {
            _standing.Add(key);
        }
    }

    /// <summary>Withdraws a standing grant. False when there was nothing to withdraw.</summary>
    public bool Revoke(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        lock (_gate)
        {
            return _standing.Remove(key);
        }
    }
}
