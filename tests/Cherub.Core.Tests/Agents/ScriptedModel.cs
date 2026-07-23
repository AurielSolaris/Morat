using Cherub.Core.Abstractions;
using Cherub.Core.Agents;
using Cherub.Core.Conversation;

namespace Cherub.Core.Tests.Agents;

/// <summary>A model that replays a fixed list of turns and records what it was asked.</summary>
internal sealed class ScriptedModel : IAgentModel
{
    private readonly Queue<ModelTurn> _turns;

    public ScriptedModel(params ModelTurn[] turns)
    {
        _turns = new Queue<ModelTurn>(turns);
    }

    public List<AgentRequest> Requests { get; } = [];

    public int CallCount => Requests.Count;

    public Task<ModelTurn> CompleteAsync(AgentRequest request, CancellationToken cancellationToken = default)
    {
        Requests.Add(request);
        var turn = _turns.Count > 0
            ? _turns.Dequeue()
            : ModelTurn.OfText("(script exhausted)");
        return Task.FromResult(turn);
    }
}
