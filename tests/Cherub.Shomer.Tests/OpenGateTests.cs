namespace Cherub.Shomer.Tests;

public class OpenGateTests
{
    [Theory]
    [InlineData(ToolRisk.Mutating)]
    [InlineData(ToolRisk.Executing)]
    public async Task Permits_everything_put_to_it(ToolRisk risk)
    {
        var verdict = await OpenGate.Instance.AskAsync(new ShomerRequest("shell_run", risk, "ls"));

        Assert.Equal(ShomerVerdict.Allow, verdict);
    }

    [Fact]
    public async Task Allows_without_recording_a_standing_grant()
    {
        var policy = new ShomerPolicy();

        await new WardedTool(new WardedStubTool(), OpenGate.Instance, policy).InvokeAsync(WardedStubTool.Call());

        // Allow, not AllowAlways: an unattended run should stay auditable per call rather than
        // quietly accumulating permissions it could hand to something else.
        Assert.Empty(policy.Grants);
    }
}
