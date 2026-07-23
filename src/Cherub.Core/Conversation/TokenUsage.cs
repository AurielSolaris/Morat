namespace Cherub.Core.Conversation;

/// <summary>
/// Token counts (and optional cost) a model reported for a response. Providers that don't
/// report usage yield null, which the loop treats as "nothing to add".
/// </summary>
public sealed record TokenUsage(int InputTokens, int OutputTokens, decimal? Cost = null)
{
    public static readonly TokenUsage Zero = new(0, 0);

    public int TotalTokens => InputTokens + OutputTokens;

    public bool IsEmpty => InputTokens == 0 && OutputTokens == 0 && Cost is null;

    public TokenUsage Add(TokenUsage? other)
    {
        if (other is null)
        {
            return this;
        }

        var cost = Cost is null && other.Cost is null ? (decimal?)null : (Cost ?? 0m) + (other.Cost ?? 0m);
        return new TokenUsage(InputTokens + other.InputTokens, OutputTokens + other.OutputTokens, cost);
    }
}
