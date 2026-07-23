namespace Cherub.Core.Conversation;

/// <summary>The result handed back to the model for a single <see cref="ToolInvocation"/>.</summary>
public sealed record ToolOutcome(string ToolUseId, string Content, bool IsError)
{
    public static ToolOutcome Ok(string toolUseId, string content) => new(toolUseId, content, false);

    public static ToolOutcome Error(string toolUseId, string message) => new(toolUseId, message, true);
}
