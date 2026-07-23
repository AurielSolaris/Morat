using System.Text.Json;
using Anthropic.Models.Messages;
using Cherub.Core.Conversation;

namespace Cherub.Anthropic;

/// <summary>
/// Converts between Cherub's transcript and the Messages API shapes. Response blocks are
/// rebuilt as parameter blocks by hand — the SDK has no ToParam() helper.
/// </summary>
internal static class AnthropicMessageMapper
{
    public static List<MessageParam> ToMessageParams(IReadOnlyList<AgentMessage> messages)
    {
        var result = new List<MessageParam>(messages.Count);
        foreach (var message in messages)
        {
            if (message.IsEmpty)
            {
                continue;
            }

            result.Add(new MessageParam
            {
                Role = message.Role == MessageRole.Assistant ? Role.Assistant : Role.User,
                Content = ToContentBlocks(message),
            });
        }

        return result;
    }

    private static List<ContentBlockParam> ToContentBlocks(AgentMessage message)
    {
        var blocks = new List<ContentBlockParam>();

        // Tool results must lead the user turn that answers a tool_use.
        foreach (var result in message.ToolResults)
        {
            blocks.Add(new ToolResultBlockParam
            {
                ToolUseID = result.ToolUseId,
                Content = result.Content,
                IsError = result.IsError,
            });
        }

        if (!string.IsNullOrEmpty(message.Text))
        {
            blocks.Add(new TextBlockParam { Text = message.Text });
        }

        foreach (var call in message.ToolCalls)
        {
            blocks.Add(new ToolUseBlockParam
            {
                ID = call.Id,
                Name = call.Name,
                Input = ToInputDictionary(call.Input),
            });
        }

        return blocks;
    }

    public static ModelTurn ToModelTurn(Message message)
    {
        var text = new List<string>();
        var calls = new List<ToolInvocation>();

        foreach (var block in message.Content)
        {
            if (block.TryPickText(out TextBlock? textBlock))
            {
                text.Add(textBlock.Text);
            }
            else if (block.TryPickToolUse(out ToolUseBlock? toolUse))
            {
                calls.Add(new ToolInvocation(
                    toolUse.ID,
                    toolUse.Name,
                    JsonSerializer.SerializeToElement(toolUse.Input)));
            }
        }

        return new ModelTurn(
            text.Count == 0 ? null : string.Join("\n", text),
            calls,
            message.StopReason?.ToString(),
            ToUsage(message.Usage));
    }

    private static TokenUsage? ToUsage(Usage? usage) =>
        usage is null ? null : new TokenUsage((int)usage.InputTokens, (int)usage.OutputTokens);

    private static Dictionary<string, JsonElement> ToInputDictionary(JsonElement input) =>
        input.ValueKind == JsonValueKind.Object
            ? input.Deserialize<Dictionary<string, JsonElement>>() ?? []
            : [];
}
