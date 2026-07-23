namespace Cherub.Core.Conversation;

/// <summary>One assistant response: its text, any tool calls it made, why it stopped, and usage.</summary>
public sealed record ModelTurn(
    string? Text,
    IReadOnlyList<ToolInvocation> ToolCalls,
    string? StopReason = null,
    TokenUsage? Usage = null)
{
    public static ModelTurn OfText(string text, string? stopReason = "end_turn") =>
        new(text, [], stopReason);

    public static ModelTurn OfToolCalls(params ToolInvocation[] calls) =>
        new(null, calls, "tool_use");

    public bool RequestsTools => ToolCalls.Count > 0;
}
