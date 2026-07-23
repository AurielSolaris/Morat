using System.Net;

namespace Cherub.OpenAI.Tests;

public class OpenAIModelCatalogTests
{
    private static OpenAIChatModel Model(StubHandler handler) =>
        new(OpenAIProviders.Custom("http://localhost:1234/v1"), new HttpClient(handler));

    [Fact]
    public async Task Lists_models_from_the_models_endpoint()
    {
        var handler = new StubHandler("""
            {
              "data": [
                {
                  "id": "openai/gpt-4", "name": "GPT-4", "context_length": 8192,
                  "pricing": { "prompt": "0.00003", "completion": "0.00006" }
                },
                { "id": "moonshotai/kimi-k2.5", "name": "Kimi" }
              ]
            }
            """);
        using var model = Model(handler);

        var models = await model.ListModelsAsync();

        Assert.Equal(2, models.Count);
        var gpt4 = models.Single(m => m.Id == "openai/gpt-4");
        Assert.Equal("GPT-4", gpt4.Name);
        Assert.Equal(8192, gpt4.ContextLength);
        // "0.00003" per token -> $30 per million.
        Assert.Equal(30m, gpt4.PromptPricePerMillion);
        Assert.Equal(60m, gpt4.CompletionPricePerMillion);
    }

    [Fact]
    public async Task Requests_the_models_endpoint_with_authorization()
    {
        var handler = new StubHandler("""{ "data": [] }""");
        using var model = new OpenAIChatModel(OpenAIProviders.OpenRouter("sk-or"), new HttpClient(handler));

        await model.ListModelsAsync();

        Assert.Equal("https://openrouter.ai/api/v1/models", handler.CapturedRequest!.RequestUri!.ToString());
        Assert.Equal("Bearer sk-or", handler.CapturedRequest.Headers.Authorization!.ToString());
    }

    [Fact]
    public async Task Lists_models_from_a_minimal_openai_shape()
    {
        var handler = new StubHandler("""{ "data": [ { "id": "gpt-4o" }, { "id": "gpt-4o-mini" } ] }""");
        using var model = Model(handler);

        var models = await model.ListModelsAsync();

        Assert.Equal(["gpt-4o", "gpt-4o-mini"], models.Select(m => m.Id));
        Assert.Null(models[0].ContextLength);
    }

    [Fact]
    public async Task Skips_entries_without_an_id()
    {
        var handler = new StubHandler("""{ "data": [ { "id": "keep" }, { "name": "no id" } ] }""");
        using var model = Model(handler);

        var models = await model.ListModelsAsync();

        Assert.Equal("keep", Assert.Single(models).Id);
    }

    [Fact]
    public async Task A_models_endpoint_failure_is_surfaced()
    {
        var handler = new StubHandler("nope", HttpStatusCode.NotFound);
        using var model = Model(handler);

        await Assert.ThrowsAsync<HttpRequestException>(() => model.ListModelsAsync());
    }
}
