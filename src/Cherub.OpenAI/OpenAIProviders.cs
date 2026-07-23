namespace Cherub.OpenAI;

/// <summary>
/// Ready-made <see cref="OpenAIOptions"/> for the services that speak this protocol.
/// Every one of these is the vendor's own OpenAI-compatible endpoint, not a shim.
/// </summary>
public static class OpenAIProviders
{
    public static OpenAIOptions OpenAI(string? apiKey = null) => new()
    {
        BaseUrl = "https://api.openai.com/v1",
        ApiKey = apiKey ?? Environment.GetEnvironmentVariable("OPENAI_API_KEY"),
        UseMaxCompletionTokens = true,
        SendReasoningEffort = true,
    };

    /// <summary>Gemini's OpenAI-compatibility layer.</summary>
    public static OpenAIOptions Gemini(string? apiKey = null) => new()
    {
        BaseUrl = "https://generativelanguage.googleapis.com/v1beta/openai",
        ApiKey = apiKey ?? Environment.GetEnvironmentVariable("GEMINI_API_KEY"),
    };

    public static OpenAIOptions Mistral(string? apiKey = null) => new()
    {
        BaseUrl = "https://api.mistral.ai/v1",
        ApiKey = apiKey ?? Environment.GetEnvironmentVariable("MISTRAL_API_KEY"),
    };

    public static OpenAIOptions OpenRouter(string? apiKey = null, string? appTitle = null) => new()
    {
        BaseUrl = "https://openrouter.ai/api/v1",
        ApiKey = apiKey ?? Environment.GetEnvironmentVariable("OPENROUTER_API_KEY"),
        Headers = new Dictionary<string, string> { ["X-Title"] = appTitle ?? "Cherub" },
    };

    /// <summary>Ollama's OpenAI-compatible endpoint. No key required.</summary>
    public static OpenAIOptions Ollama(string? baseUrl = null) => new()
    {
        BaseUrl = baseUrl ?? Environment.GetEnvironmentVariable("OLLAMA_HOST") ?? "http://localhost:11434/v1",
    };

    /// <summary>A llama.cpp server started with <c>--host</c>/<c>--port</c>. No key required.</summary>
    public static OpenAIOptions LlamaCpp(string? baseUrl = null) => new()
    {
        BaseUrl = baseUrl ?? "http://localhost:8080/v1",
    };

    /// <summary>Any other compatible endpoint.</summary>
    public static OpenAIOptions Custom(string baseUrl, string? apiKey = null) => new()
    {
        BaseUrl = baseUrl,
        ApiKey = apiKey,
    };
}
