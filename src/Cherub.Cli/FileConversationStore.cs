using Cherub.Config;
using Cherub.Core.Conversation;
using Cherub.Sessions;
using Cherub.Tui;

namespace Cherub.Cli;

/// <summary>Backs the shell's <see cref="IConversationStore"/> with the on-disk <see cref="ConversationStore"/>.</summary>
public sealed class FileConversationStore : IConversationStore
{
    private readonly ConversationStore _store;

    public FileConversationStore(ConfigPaths paths) => _store = new ConversationStore(paths.ConversationsDirectory);

    public string StartNew() => _store.NewId();

    public void Save(string id, IReadOnlyList<AgentMessage> transcript, string provider, string model)
    {
        // Preserve the original creation time across in-place saves; only Updated moves.
        var created = _store.Load(id)?.Created ?? DateTimeOffset.Now;
        _store.Save(new ConversationRecord(id, created, DateTimeOffset.Now, provider, model, transcript));
    }

    public IReadOnlyList<ConversationSummary> List() =>
        [.. _store.List().Select(r => new ConversationSummary(r.Id, r.Updated, Title(r.Messages), r.Messages.Count))];

    public ResumedConversation? Resume(string idOrPrefix)
    {
        var id = _store.Resolve(idOrPrefix);
        if (id is null)
        {
            return null;
        }

        var record = _store.Load(id);
        return record is null ? null : new ResumedConversation(id, record.Messages);
    }

    // The first thing the user typed, trimmed to one short line — enough to recognise a conversation.
    private static string Title(IReadOnlyList<AgentMessage> messages)
    {
        var first = messages.FirstOrDefault(m => m.Role == MessageRole.User && !string.IsNullOrWhiteSpace(m.Text));
        if (first?.Text is not { } text)
        {
            return "(no prompt yet)";
        }

        var line = text.ReplaceLineEndings(" ").Trim();
        return line.Length <= 60 ? line : line[..59] + "…";
    }
}
