namespace Cherub.Shomer.Tests;

public class SealedGateTests
{
    [Theory]
    [InlineData(ToolRisk.Mutating)]
    [InlineData(ToolRisk.Executing)]
    public async Task Refuses_everything_put_to_it(ToolRisk risk)
    {
        var verdict = await SealedGate.Instance.AskAsync(new ShomerRequest("fs_write", risk, "/work/a.txt"));

        Assert.Equal(ShomerVerdict.Deny, verdict);
    }

    [Fact]
    public async Task Never_grants_standing_permission()
    {
        var inner = new WardedStubTool();
        var policy = new ShomerPolicy();

        await new WardedTool(inner, SealedGate.Instance, policy).InvokeAsync(WardedStubTool.Call());

        Assert.Empty(policy.Grants);
        Assert.Equal(0, inner.Calls);
    }
}
