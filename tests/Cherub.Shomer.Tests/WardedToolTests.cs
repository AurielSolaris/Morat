namespace Cherub.Shomer.Tests;

public class WardedToolTests
{
    [Fact]
    public async Task Runs_the_inner_tool_when_the_operator_allows()
    {
        var inner = new WardedStubTool();
        var shomer = new ScriptedShomer(ShomerVerdict.Allow);
        var warded = new WardedTool(inner, shomer, new ShomerPolicy());

        var outcome = await warded.InvokeAsync(WardedStubTool.Call());

        Assert.False(outcome.IsError);
        Assert.Equal(1, inner.Calls);
    }

    [Fact]
    public async Task Does_not_run_the_inner_tool_when_denied()
    {
        var inner = new WardedStubTool();
        var warded = new WardedTool(inner, new ScriptedShomer(ShomerVerdict.Deny), new ShomerPolicy());

        var outcome = await warded.InvokeAsync(WardedStubTool.Call());

        Assert.True(outcome.IsError);
        Assert.Equal(0, inner.Calls);
    }

    [Fact]
    public async Task Tells_the_model_a_denial_is_final()
    {
        var warded = new WardedTool(
            new WardedStubTool(), new ScriptedShomer(ShomerVerdict.Deny), new ShomerPolicy());

        var outcome = await warded.InvokeAsync(WardedStubTool.Call());

        Assert.Contains("Denied by the operator", outcome.Content);
        Assert.Contains("Do not retry", outcome.Content);
    }

    [Fact]
    public async Task Asks_again_on_a_second_call_when_allowed_only_once()
    {
        var shomer = new ScriptedShomer(ShomerVerdict.Allow, ShomerVerdict.Allow);
        var warded = new WardedTool(new WardedStubTool(), shomer, new ShomerPolicy());

        await warded.InvokeAsync(WardedStubTool.Call());
        await warded.InvokeAsync(WardedStubTool.Call());

        Assert.Equal(2, shomer.Asked.Count);
    }

    [Fact]
    public async Task Stops_asking_after_allow_always()
    {
        var inner = new WardedStubTool();
        var shomer = new ScriptedShomer(ShomerVerdict.AllowAlways);
        var policy = new ShomerPolicy();
        var warded = new WardedTool(inner, shomer, policy);

        await warded.InvokeAsync(WardedStubTool.Call());
        await warded.InvokeAsync(WardedStubTool.Call());

        Assert.Single(shomer.Asked);
        Assert.Equal(2, inner.Calls);
        Assert.Equal([WardedStubTool.Name], policy.Grants);
    }

    [Fact]
    public async Task Skips_the_watchman_when_the_tool_wants_no_consent()
    {
        var inner = new WardedStubTool { Description = _ => null };
        var shomer = new ScriptedShomer();
        var warded = new WardedTool(inner, shomer, new ShomerPolicy());

        await warded.InvokeAsync(WardedStubTool.Call());

        Assert.Empty(shomer.Asked);
        Assert.Equal(1, inner.Calls);
    }

    [Fact]
    public async Task Skips_the_watchman_for_a_read_only_call()
    {
        var inner = new WardedStubTool
        {
            Description = _ => new ShomerRequest(WardedStubTool.Name, ToolRisk.ReadOnly, "/work/a.txt"),
        };
        var shomer = new ScriptedShomer();

        await new WardedTool(inner, shomer, new ShomerPolicy()).InvokeAsync(WardedStubTool.Call());

        Assert.Empty(shomer.Asked);
    }

    [Fact]
    public async Task Passes_the_tools_own_request_to_the_watchman()
    {
        var shomer = new ScriptedShomer(ShomerVerdict.Allow);
        var inner = new WardedStubTool
        {
            Description = _ => new ShomerRequest(
                WardedStubTool.Name, ToolRisk.Mutating, "/work/notes.md", "+ a line"),
        };

        await new WardedTool(inner, shomer, new ShomerPolicy()).InvokeAsync(WardedStubTool.Call());

        var asked = Assert.Single(shomer.Asked);
        Assert.Equal("/work/notes.md", asked.Target);
        Assert.Equal("+ a line", asked.Preview);
    }

    [Fact]
    public void Exposes_the_inner_schema_unchanged()
    {
        var inner = new WardedStubTool();

        var warded = new WardedTool(inner, new ScriptedShomer(), new ShomerPolicy());

        Assert.Same(inner.Schema, warded.Schema);
    }

    [Fact]
    public void Passes_the_inner_description_through()
    {
        var inner = new WardedStubTool();

        var warded = new WardedTool(inner, new ScriptedShomer(), new ShomerPolicy());

        // Wrapping a tool must not hide what it would ask for.
        Assert.Equal(inner.Describe(WardedStubTool.Call()), warded.Describe(WardedStubTool.Call()));
    }

    [Fact]
    public void Refuses_at_composition_to_ward_a_tool_that_cannot_describe_itself()
    {
        var ex = Assert.Throws<ArgumentException>(
            () => new WardedTool(new UnwardedStubTool(), new ScriptedShomer(), new ShomerPolicy()));

        Assert.Contains("stub_bare", ex.Message);
    }
}
