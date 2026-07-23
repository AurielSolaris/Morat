using Cherub.Core.Agents;

namespace Cherub.Core.Abstractions;

/// <summary>
/// An optional capability a model backend may implement to list the models it offers. The
/// shell uses it for `/models`; a backend that doesn't implement it simply can't list.
/// </summary>
public interface IModelCatalog
{
    Task<IReadOnlyList<ModelInfo>> ListModelsAsync(CancellationToken cancellationToken = default);
}
