using Cherub.Core.Conversation;

namespace Cherub.Tui;

/// <summary>
/// Persistence for the session's conversation, kept behind a seam so the shell (and this whole
/// project) stays unaware of where or how history is stored — mirroring <see cref="IModelStore"/>.
/// </summary>
public interface IConversationStore
{
    /// <summary>Mints an id for a new conversation.</summary>
    string StartNew();

    /// <summary>Writes the current transcript under <paramref name="id"/>, overwriting in place.</summary>
    void Save(string id, IReadOnlyList<AgentMessage> transcript, string provider, string model);

    /// <summary>Saved conversations, newest first.</summary>
    IReadOnlyList<ConversationSummary> List();

    /// <summary>Loads a conversation by id or unambiguous prefix, or null if none matches.</summary>
    ResumedConversation? Resume(string idOrPrefix);
}
