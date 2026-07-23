using Cherub.Core.Conversation;

namespace Cherub.Sessions;

/// <summary>
/// One saved conversation, as it lives on disk. The full transcript is kept so a session can be
/// resumed exactly; <see cref="Provider"/> and <see cref="Model"/> record what produced it.
/// </summary>
public sealed record ConversationRecord(
    string Id,
    DateTimeOffset Created,
    DateTimeOffset Updated,
    string Provider,
    string Model,
    IReadOnlyList<AgentMessage> Messages);
