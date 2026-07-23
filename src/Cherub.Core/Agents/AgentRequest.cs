using Cherub.Core.Conversation;
using Cherub.Core.Tools;

namespace Cherub.Core.Agents;

/// <summary>Everything a model backend needs for one round trip.</summary>
public sealed record AgentRequest(
    IReadOnlyList<AgentMessage> Messages,
    IReadOnlyList<ToolSchema> Tools,
    AgentOptions Options);
