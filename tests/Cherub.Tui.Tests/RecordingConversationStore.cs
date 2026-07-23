using Cherub.Core.Conversation;

namespace Cherub.Tui.Tests;

/// <summary>An in-memory <see cref="IConversationStore"/> for exercising the shell's history commands.</summary>
internal sealed class RecordingConversationStore : IConversationStore
{
    private int _counter;

    public List<(string Id, int Count)> Saves { get; } = [];

    public Dictionary<string, IReadOnlyList<AgentMessage>> Stored { get; } = new(StringComparer.Ordinal);

    public List<ConversationSummary> Summaries { get; } = [];

    public string StartNew() => $"conv-{++_counter}";

    public void Save(string id, IReadOnlyList<AgentMessage> transcript, string provider, string model)
    {
        Saves.Add((id, transcript.Count));
        Stored[id] = [.. transcript];
    }

    public IReadOnlyList<ConversationSummary> List() => Summaries;

    public ResumedConversation? Resume(string idOrPrefix) =>
        Stored.TryGetValue(idOrPrefix, out var messages) ? new ResumedConversation(idOrPrefix, messages) : null;
}
