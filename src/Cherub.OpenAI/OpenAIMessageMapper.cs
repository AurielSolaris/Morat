using System.Text.Json;
using Cherub.Core.Agents;
using Cherub.Core.Conversation;
using Cherub.Core.Tools;

namespace Cherub.OpenAI;

/// <summary>Translates between Cherub's transcript and the chat-completions shapes.</summary>
internal static class OpenAIMessageMapper
{
    public static List<OpenAIWire.ChatMessage> ToWireMessages(
        IReadOnlyList<AgentMessage> messages,
        string? systemPrompt)
    {
        var wire = new List<OpenAIWire.ChatMessage>();

        if (!string.IsNullOrWhiteSpace(systemPrompt))
        {
            wire.Add(new OpenAIWire.ChatMessage { Role = "system", Content = systemPrompt });
        }

        foreach (var message in messages)
        {
            if (message.IsEmpty)
            {
                continue;
            }

            // Tool results are their own messages in this protocol, one per call.
            foreach (var result in message.ToolResults)
            {
                wire.Add(new OpenAIWire.ChatMessage
                {
                    Role = "tool",
                    ToolCallId = result.ToolUseId,
                    Content = result.IsError ? $"ERROR: {result.Content}" : result.Content,
                });
            }

            if (message.Role == MessageRole.Assistant)
            {
                if (message.Text is null && message.ToolCalls.Count == 0)
                {
                    continue;
                }

                wire.Add(new OpenAIWire.ChatMessage
                {
                    Role = "assistant",
                    Content = message.Text,
                    ToolCalls = message.ToolCalls.Count == 0 ? null : [.. message.ToolCalls.Select(ToWireCall)],
                });
            }
            else if (!string.IsNullOrEmpty(message.Text))
            {
                wire.Add(new OpenAIWire.ChatMessage { Role = "user", Content = message.Text });
            }
        }

        return wire;
    }

    public static List<OpenAIWire.ToolDefinition> ToWireTools(IReadOnlyList<ToolSchema> schemas) =>
        [.. schemas.Select(schema => new OpenAIWire.ToolDefinition
        {
            Function = new OpenAIWire.FunctionDefinition
            {
                Name = schema.Name,
                Description = schema.Description,
                Parameters = BuildParameters(schema),
            },
        })];

    public static ModelTurn ToModelTurn(OpenAIWire.ChatResponse response)
    {
        if (response.Error is { } error)
        {
            throw new InvalidOperationException($"Provider error: {error.Message ?? error.Type ?? "unknown"}");
        }

        var choice = response.Choices.Count > 0 ? response.Choices[0] : null;
        var message = choice?.Message;
        var calls = new List<ToolInvocation>();

        foreach (var call in message?.ToolCalls ?? [])
        {
            calls.Add(new ToolInvocation(call.Id, call.Function.Name, ParseArguments(call.Function.Arguments)));
        }

        return new ModelTurn(
            string.IsNullOrEmpty(message?.Content) ? null : message.Content,
            calls,
            choice?.FinishReason,
            ToUsage(response.Usage));
    }

    private static TokenUsage? ToUsage(OpenAIWire.Usage? usage) =>
        usage is null ? null : new TokenUsage(usage.PromptTokens, usage.CompletionTokens, usage.Cost);

    public static string ToWireEffort(ReasoningEffort effort) => effort switch
    {
        ReasoningEffort.Low => "low",
        ReasoningEffort.Medium => "medium",
        ReasoningEffort.XHigh or ReasoningEffort.Max => "high",
        _ => "high",
    };

    private static OpenAIWire.ToolCall ToWireCall(ToolInvocation call) => new()
    {
        Id = call.Id,
        Function = new OpenAIWire.FunctionCall
        {
            Name = call.Name,
            Arguments = call.Input.ValueKind == JsonValueKind.Undefined ? "{}" : call.Input.GetRawText(),
        },
    };

    private static JsonElement BuildParameters(ToolSchema schema)
    {
        var properties = string.IsNullOrWhiteSpace(schema.PropertiesJson) ? "{}" : schema.PropertiesJson;
        var required = JsonSerializer.Serialize(schema.Required);
        var json = $$"""
            { "type": "object", "properties": {{properties}}, "required": {{required}} }
            """;
        return JsonDocument.Parse(json).RootElement.Clone();
    }

    private static JsonElement ParseArguments(string? arguments)
    {
        if (string.IsNullOrWhiteSpace(arguments))
        {
            return JsonDocument.Parse("{}").RootElement.Clone();
        }

        try
        {
            return JsonDocument.Parse(arguments).RootElement.Clone();
        }
        catch (JsonException)
        {
            // Smaller local models sometimes emit malformed argument strings. Hand the raw
            // text through so the tool can report a useful error instead of the loop dying.
            return JsonSerializer.SerializeToElement(new { _raw = arguments });
        }
    }
}
