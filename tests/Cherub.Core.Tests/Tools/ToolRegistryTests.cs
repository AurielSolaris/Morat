using Cherub.Core.Tools;

namespace Cherub.Core.Tests.Tools;

public class ToolRegistryTests
{
    private static DelegateTool Tool(string name) =>
        DelegateTool.FromText(ToolSchema.Create(name, $"The {name} tool."), _ => name);

    [Fact]
    public void Exposes_schemas_in_registration_order()
    {
        var registry = new ToolRegistry(Tool("alpha"), Tool("beta"));

        Assert.Equal(["alpha", "beta"], registry.Schemas.Select(s => s.Name));
    }

    [Fact]
    public void Resolves_a_registered_tool_by_name()
    {
        var registry = new ToolRegistry(Tool("alpha"));

        Assert.True(registry.TryGet("alpha", out var tool));
        Assert.Equal("alpha", tool.Schema.Name);
    }

    [Fact]
    public void Reports_a_miss_without_throwing()
    {
        var registry = new ToolRegistry(Tool("alpha"));

        Assert.False(registry.TryGet("nope", out _));
    }

    [Fact]
    public void Lookup_is_case_sensitive()
    {
        var registry = new ToolRegistry(Tool("alpha"));

        Assert.False(registry.TryGet("Alpha", out _));
    }

    [Fact]
    public void Rejects_a_duplicate_name()
    {
        var registry = new ToolRegistry(Tool("alpha"));

        var ex = Assert.Throws<InvalidOperationException>(() => registry.Add(Tool("alpha")));
        Assert.Contains("alpha", ex.Message);
    }

    [Fact]
    public void Add_returns_the_registry_so_calls_chain()
    {
        var registry = new ToolRegistry().Add(Tool("alpha")).Add(Tool("beta"));

        Assert.Equal(2, registry.Schemas.Count);
    }
}
