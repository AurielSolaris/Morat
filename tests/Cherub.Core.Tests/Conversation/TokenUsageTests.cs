using Cherub.Core.Conversation;

namespace Cherub.Core.Tests.Conversation;

public class TokenUsageTests
{
    [Fact]
    public void Total_is_input_plus_output()
    {
        Assert.Equal(15, new TokenUsage(10, 5).TotalTokens);
    }

    [Fact]
    public void Zero_is_empty()
    {
        Assert.True(TokenUsage.Zero.IsEmpty);
        Assert.False(new TokenUsage(1, 0).IsEmpty);
        Assert.False(new TokenUsage(0, 0, Cost: 0.5m).IsEmpty);
    }

    [Fact]
    public void Add_sums_tokens()
    {
        var total = new TokenUsage(10, 5).Add(new TokenUsage(3, 7));

        Assert.Equal(13, total.InputTokens);
        Assert.Equal(12, total.OutputTokens);
    }

    [Fact]
    public void Add_treats_null_as_nothing()
    {
        var usage = new TokenUsage(10, 5);

        Assert.Same(usage, usage.Add(null));
    }

    [Fact]
    public void Add_keeps_cost_null_when_neither_side_reports_it()
    {
        Assert.Null(new TokenUsage(1, 1).Add(new TokenUsage(1, 1)).Cost);
    }

    [Fact]
    public void Add_sums_cost_when_present()
    {
        var total = new TokenUsage(1, 1, 0.25m).Add(new TokenUsage(1, 1, 0.75m));

        Assert.Equal(1.0m, total.Cost);
    }

    [Fact]
    public void Add_carries_one_sided_cost()
    {
        Assert.Equal(0.5m, new TokenUsage(1, 1).Add(new TokenUsage(1, 1, 0.5m)).Cost);
    }
}
