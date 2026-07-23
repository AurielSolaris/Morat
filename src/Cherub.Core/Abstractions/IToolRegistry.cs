using Cherub.Core.Tools;

namespace Cherub.Core.Abstractions;

/// <summary>Name-addressable lookup of the tools exposed to a model.</summary>
public interface IToolRegistry
{
    IReadOnlyList<ToolSchema> Schemas { get; }

    bool TryGet(string name, out ITool tool);
}
