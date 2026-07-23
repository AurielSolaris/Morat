using Cherub.Core.Agents;
using Cherub.Core.Conversation;

namespace Cherub.Core.Abstractions;

/// <summary>
/// A model backend. Implementations translate the provider-neutral request into
/// a provider call and the provider response back into a <see cref="ModelTurn"/>.
/// </summary>
public interface IAgentModel
{
    Task<ModelTurn> CompleteAsync(AgentRequest request, CancellationToken cancellationToken = default);
}
