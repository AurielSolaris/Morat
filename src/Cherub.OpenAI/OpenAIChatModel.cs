using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Cherub.Core.Abstractions;
using Cherub.Core.Agents;
using Cherub.Core.Conversation;

namespace Cherub.OpenAI;

/// <summary>
/// Backs the agent loop with any OpenAI-protocol chat-completions endpoint —
/// OpenAI, Gemini's compatibility layer, Mistral, OpenRouter, Ollama, llama.cpp.
/// Speaks the protocol over plain HTTP, so there is no vendor SDK to track.
/// </summary>
public sealed class OpenAIChatModel : IAgentModel, IModelCatalog, IDisposable
{
    private readonly OpenAIOptions _options;
    private readonly HttpClient _client;
    private readonly bool _ownsClient;

    public OpenAIChatModel(OpenAIOptions options, HttpClient? client = null)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _ownsClient = client is null;
        _client = client ?? new HttpClient { Timeout = options.Timeout };
    }

    public async Task<ModelTurn> CompleteAsync(
        AgentRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var bodyJson = JsonSerializer.Serialize(BuildBody(request), OpenAIWire.Json);
        using var message = ApplyHeaders(new HttpRequestMessage(HttpMethod.Post, _options.Endpoint)
        {
            Content = new StringContent(bodyJson, Encoding.UTF8, "application/json"),
        });

        using var response = await _client.SendAsync(message, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var detail = await response.Content.ReadAsStringAsync(cancellationToken);
            DumpDebug(bodyJson, (int)response.StatusCode, detail);
            throw new HttpRequestException(
                $"{_options.Endpoint} returned {(int)response.StatusCode}: {Trim(detail)}");
        }

        // On the normal path the body is streamed straight into the parser. Under Debug it is read
        // as text first so the raw response can be shown before it is parsed.
        OpenAIWire.ChatResponse? payload;
        if (_options.Debug)
        {
            var raw = await response.Content.ReadAsStringAsync(cancellationToken);
            DumpDebug(bodyJson, (int)response.StatusCode, raw);
            payload = JsonSerializer.Deserialize<OpenAIWire.ChatResponse>(raw, OpenAIWire.Json);
        }
        else
        {
            payload = await response.Content.ReadFromJsonAsync<OpenAIWire.ChatResponse>(
                OpenAIWire.Json,
                cancellationToken);
        }

        return payload is null
            ? throw new InvalidOperationException($"{_options.Endpoint} returned an empty body.")
            : OpenAIMessageMapper.ToModelTurn(payload);
    }

    private OpenAIWire.ChatRequest BuildBody(AgentRequest request)
    {
        var options = request.Options;
        return new OpenAIWire.ChatRequest
        {
            Model = options.Model,
            Messages = OpenAIMessageMapper.ToWireMessages(request.Messages, options.SystemPrompt),
            MaxTokens = _options.UseMaxCompletionTokens ? null : options.MaxTokens,
            MaxCompletionTokens = _options.UseMaxCompletionTokens ? options.MaxTokens : null,
            Tools = request.Tools.Count == 0 ? null : OpenAIMessageMapper.ToWireTools(request.Tools),
            ToolChoice = request.Tools.Count == 0 ? null : "auto",
            ReasoningEffort = _options.SendReasoningEffort
                ? OpenAIMessageMapper.ToWireEffort(options.Effort)
                : null,
            Temperature = _options.Temperature,
            TopP = _options.TopP,
            Seed = _options.Seed,
            Reasoning = BuildReasoning(),
            ResponseFormat = BuildResponseFormat(),
        };
    }

    private OpenAIWire.Reasoning? BuildReasoning() =>
        _options.ReasoningEffort is null && _options.ReasoningMaxTokens is null && _options.ReasoningExclude is null
            ? null
            : new OpenAIWire.Reasoning
            {
                Effort = _options.ReasoningEffort,
                MaxTokens = _options.ReasoningMaxTokens,
                Exclude = _options.ReasoningExclude,
            };

    private JsonElement? BuildResponseFormat()
    {
        var value = _options.ResponseFormat?.Trim();
        if (string.IsNullOrEmpty(value))
        {
            return null;
        }

        // A bare word is shorthand for {"type": word}; a JSON object is passed through as-is.
        var json = value.StartsWith('{') ? value : $$"""{"type":{{JsonSerializer.Serialize(value)}}}""";
        return JsonDocument.Parse(json).RootElement.Clone();
    }

    private void DumpDebug(string requestBody, int status, string responseBody)
    {
        if (!_options.Debug)
        {
            return;
        }

        var writer = Console.Error;
        writer.WriteLine();
        writer.WriteLine($"===== CHERUB DEBUG {DateTime.Now:HH:mm:ss}  POST {_options.Endpoint} =====");
        writer.WriteLine("--- request body (no credentials — key is in the header) ---");
        writer.WriteLine(requestBody);
        writer.WriteLine($"--- response {status} ---");
        writer.WriteLine(responseBody);
        writer.WriteLine("===== end debug =====");
        writer.Flush();
    }

    private HttpRequestMessage ApplyHeaders(HttpRequestMessage message)
    {
        if (!string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
        }

        foreach (var (name, value) in _options.Headers)
        {
            message.Headers.TryAddWithoutValidation(name, value);
        }

        return message;
    }

    public async Task<IReadOnlyList<ModelInfo>> ListModelsAsync(CancellationToken cancellationToken = default)
    {
        using var message = ApplyHeaders(new HttpRequestMessage(HttpMethod.Get, _options.ModelsEndpoint));
        using var response = await _client.SendAsync(message, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var detail = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new HttpRequestException(
                $"{_options.ModelsEndpoint} returned {(int)response.StatusCode}: {Trim(detail)}");
        }

        var payload = await response.Content.ReadFromJsonAsync<OpenAIWire.ModelsResponse>(
            OpenAIWire.Json,
            cancellationToken);

        if (payload?.Error is { } error)
        {
            throw new InvalidOperationException($"Provider error: {error.Message ?? error.Type ?? "unknown"}");
        }

        return [.. (payload?.Data ?? [])
            .Where(entry => !string.IsNullOrWhiteSpace(entry.Id))
            .Select(ToModelInfo)];
    }

    private static ModelInfo ToModelInfo(OpenAIWire.ModelEntry entry) => new(
        entry.Id!,
        entry.Name,
        entry.ContextLength,
        PerMillion(entry.Pricing?.Prompt),
        PerMillion(entry.Pricing?.Completion));

    // Wire prices are per token as strings ("0.00003"); show them as $ per million tokens.
    private static decimal? PerMillion(string? perToken) =>
        decimal.TryParse(perToken, System.Globalization.NumberStyles.Any,
            System.Globalization.CultureInfo.InvariantCulture, out var value)
            ? value * 1_000_000m
            : null;

    private static string Trim(string detail) =>
        detail.Length <= 800 ? detail : detail[..800] + "…";

    public void Dispose()
    {
        if (_ownsClient)
        {
            _client.Dispose();
        }
    }
}
