using System.Text.Json;
using System.Text.Json.Serialization;

namespace Cherub.OpenAI;

/// <summary>
/// The chat-completions wire contract. Kept together because it is one contract;
/// nothing here has behaviour.
/// </summary>
internal static class OpenAIWire
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    internal sealed record ChatRequest
    {
        [JsonPropertyName("model")] public required string Model { get; init; }
        [JsonPropertyName("messages")] public required IReadOnlyList<ChatMessage> Messages { get; init; }
        [JsonPropertyName("max_tokens")] public int? MaxTokens { get; init; }
        [JsonPropertyName("max_completion_tokens")] public int? MaxCompletionTokens { get; init; }
        [JsonPropertyName("tools")] public IReadOnlyList<ToolDefinition>? Tools { get; init; }
        [JsonPropertyName("tool_choice")] public string? ToolChoice { get; init; }
        [JsonPropertyName("reasoning_effort")] public string? ReasoningEffort { get; init; }
        [JsonPropertyName("temperature")] public double? Temperature { get; init; }
        [JsonPropertyName("top_p")] public double? TopP { get; init; }
        [JsonPropertyName("seed")] public int? Seed { get; init; }
        [JsonPropertyName("reasoning")] public Reasoning? Reasoning { get; init; }
        [JsonPropertyName("response_format")] public JsonElement? ResponseFormat { get; init; }
    }

    internal sealed record Reasoning
    {
        [JsonPropertyName("effort")] public string? Effort { get; init; }
        [JsonPropertyName("max_tokens")] public int? MaxTokens { get; init; }
        [JsonPropertyName("exclude")] public bool? Exclude { get; init; }
    }

    internal sealed record ChatMessage
    {
        [JsonPropertyName("role")] public required string Role { get; init; }
        [JsonPropertyName("content")] public string? Content { get; init; }
        [JsonPropertyName("tool_calls")] public IReadOnlyList<ToolCall>? ToolCalls { get; init; }
        [JsonPropertyName("tool_call_id")] public string? ToolCallId { get; init; }
    }

    internal sealed record ToolCall
    {
        [JsonPropertyName("id")] public required string Id { get; init; }
        [JsonPropertyName("type")] public string Type { get; init; } = "function";
        [JsonPropertyName("function")] public required FunctionCall Function { get; init; }
    }

    internal sealed record FunctionCall
    {
        [JsonPropertyName("name")] public required string Name { get; init; }

        /// <summary>Arguments are a JSON <em>string</em> on the wire, not an object.</summary>
        [JsonPropertyName("arguments")] public string Arguments { get; init; } = "{}";
    }

    internal sealed record ToolDefinition
    {
        [JsonPropertyName("type")] public string Type { get; init; } = "function";
        [JsonPropertyName("function")] public required FunctionDefinition Function { get; init; }
    }

    internal sealed record FunctionDefinition
    {
        [JsonPropertyName("name")] public required string Name { get; init; }
        [JsonPropertyName("description")] public string? Description { get; init; }
        [JsonPropertyName("parameters")] public required JsonElement Parameters { get; init; }
    }

    internal sealed record ChatResponse
    {
        [JsonPropertyName("choices")] public IReadOnlyList<Choice> Choices { get; init; } = [];
        [JsonPropertyName("usage")] public Usage? Usage { get; init; }
        [JsonPropertyName("error")] public ErrorBody? Error { get; init; }
    }

    internal sealed record Usage
    {
        [JsonPropertyName("prompt_tokens")] public int PromptTokens { get; init; }
        [JsonPropertyName("completion_tokens")] public int CompletionTokens { get; init; }

        /// <summary>Some OpenAI-compatible servers (e.g. OpenRouter) report a credit cost here.</summary>
        [JsonPropertyName("cost")] public decimal? Cost { get; init; }
    }

    internal sealed record Choice
    {
        [JsonPropertyName("message")] public ChatMessage? Message { get; init; }
        [JsonPropertyName("finish_reason")] public string? FinishReason { get; init; }
    }

    internal sealed record ErrorBody
    {
        [JsonPropertyName("message")] public string? Message { get; init; }
        [JsonPropertyName("type")] public string? Type { get; init; }
    }

    internal sealed record ModelsResponse
    {
        [JsonPropertyName("data")] public IReadOnlyList<ModelEntry> Data { get; init; } = [];
        [JsonPropertyName("error")] public ErrorBody? Error { get; init; }
    }

    internal sealed record ModelEntry
    {
        [JsonPropertyName("id")] public string? Id { get; init; }
        [JsonPropertyName("name")] public string? Name { get; init; }
        [JsonPropertyName("context_length")] public int? ContextLength { get; init; }
        [JsonPropertyName("pricing")] public ModelPricing? Pricing { get; init; }
    }

    internal sealed record ModelPricing
    {
        // Per-token prices arrive as strings on the wire (e.g. "0.00003").
        [JsonPropertyName("prompt")] public string? Prompt { get; init; }
        [JsonPropertyName("completion")] public string? Completion { get; init; }
    }
}
