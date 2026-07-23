using Cherub.Core.Abstractions;

namespace Cherub.Core.Tools;

/// <summary>Default <see cref="IToolRegistry"/>: case-sensitive, duplicate-rejecting, insertion-ordered.</summary>
public sealed class ToolRegistry : IToolRegistry
{
    private readonly Dictionary<string, ITool> _tools = [];
    private readonly List<ToolSchema> _schemas = [];

    public ToolRegistry(params IEnumerable<ITool> tools)
    {
        foreach (var tool in tools)
        {
            Add(tool);
        }
    }

    public IReadOnlyList<ToolSchema> Schemas => _schemas;

    public ToolRegistry Add(ITool tool)
    {
        ArgumentNullException.ThrowIfNull(tool);

        var name = tool.Schema.Name;
        if (!_tools.TryAdd(name, tool))
        {
            throw new InvalidOperationException($"A tool named '{name}' is already registered.");
        }

        _schemas.Add(tool.Schema);
        return this;
    }

    public bool TryGet(string name, out ITool tool) => _tools.TryGetValue(name, out tool!);
}
