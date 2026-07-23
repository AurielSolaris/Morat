namespace Cherub.Core.Conversation;

/// <summary>
/// A single turn of transcript. An assistant message carries text and/or tool calls;
/// a user message carries text and/or the tool results answering the previous turn.
/// </summary>
public sealed record AgentMessage(
    MessageRole Role,
    string? Text,
    IReadOnlyList<ToolInvocation> ToolCalls,
    IReadOnlyList<ToolOutcome> ToolResults)
{
    public static AgentMessage FromUser(string text) =>
        new(MessageRole.User, text, [], []);

    public static AgentMessage FromAssistant(ModelTurn turn) =>
        new(MessageRole.Assistant, turn.Text, turn.ToolCalls, []);

    public static AgentMessage FromToolResults(IReadOnlyList<ToolOutcome> results) =>
        new(MessageRole.User, null, [], results);

    public bool IsEmpty => string.IsNullOrEmpty(Text) && ToolCalls.Count == 0 && ToolResults.Count == 0;
}
