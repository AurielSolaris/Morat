using Cherub.Core.Conversation;

namespace Cherub.Core.Agents;

/// <summary>The outcome of a run, including the full transcript so it can be continued.</summary>
public sealed record AgentResult(
    string Text,
    IReadOnlyList<AgentMessage> Transcript,
    int Iterations,
    AgentStopReason StopReason,
    TokenUsage Usage);
