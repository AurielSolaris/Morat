using Cherub.Core.Conversation;

namespace Cherub.Tui;

/// <summary>A conversation loaded back for <c>/resume</c>: its resolved id and full transcript.</summary>
public sealed record ResumedConversation(string Id, IReadOnlyList<AgentMessage> Messages);
