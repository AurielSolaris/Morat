using System.Net;
using System.Text.Json;
using Cherub.Core.Agents;
using Cherub.Core.Conversation;
using Cherub.Core.Tools;

namespace Cherub.OpenAI.Tests;

public class OpenAIChatModelTests
{
    private static readonly ToolSchema FetchSchema = ToolSchema.Create(
        "http_fetch",
        "Fetch a URL.",
        """{ "url": { "type": "string" } }""",
        "url");

    private static AgentRequest Request(
        IReadOnlyList<AgentMessage>? messages = null,
        IReadOnlyList<ToolSchema>? tools = null,
        AgentOptions? options = null) =>
        new(messages ?? [AgentMessage.FromUser("hello")],
            tools ?? [],
            options ?? new AgentOptions { Model = "test-model" });

    private static OpenAIChatModel Model(StubHandler handler, OpenAIOptions? options = null) =>
        new(options ?? OpenAIProviders.Custom("http://localhost:1234/v1"), new HttpClient(handler));

    [Fact]
    public async Task Posts_to_the_chat_completions_endpoint()
    {
        var handler = StubHandler.Replying("hi");
        using var model = Model(handler);

        await model.CompleteAsync(Request());

        Assert.Equal(HttpMethod.Post, handler.CapturedRequest!.Method);
        Assert.Equal("http://localhost:1234/v1/chat/completions", handler.CapturedRequest.RequestUri!.ToString());
    }

    [Fact]
    public async Task Returns_the_assistant_text()
    {
        using var model = Model(StubHandler.Replying("the answer"));

        var turn = await model.CompleteAsync(Request());

        Assert.Equal("the answer", turn.Text);
        Assert.False(turn.RequestsTools);
        Assert.Equal("stop", turn.StopReason);
    }

    [Fact]
    public async Task Maps_tool_calls_back_into_invocations()
    {
        var handler = new StubHandler("""
            {
              "choices": [ {
                "message": {
                  "role": "assistant",
                  "content": null,
                  "tool_calls": [ {
                    "id": "call_1",
                    "type": "function",
                    "function": { "name": "http_fetch", "arguments": "{\"url\":\"https://example.com\"}" }
                  } ]
                },
                "finish_reason": "tool_calls"
              } ]
            }
            """);
        using var model = Model(handler);

        var turn = await model.CompleteAsync(Request(tools: [FetchSchema]));

        var call = Assert.Single(turn.ToolCalls);
        Assert.Equal("call_1", call.Id);
        Assert.Equal("http_fetch", call.Name);
        Assert.Equal("https://example.com", call.GetString("url"));
    }

    [Fact]
    public async Task Parses_geminis_exact_tool_call_shape_over_openrouter()
    {
        // Verbatim body captured from google/gemini-2.5-flash via OpenRouter. It differs from the
        // canonical shape by an extra "index" on the call and sibling null fields on the message.
        var handler = new StubHandler("""
            {"id":"gen-1","object":"chat.completion","model":"google/gemini-2.5-flash","provider":"Google",
             "choices":[{"index":0,"logprobs":null,"finish_reason":"tool_calls","native_finish_reason":"STOP",
              "message":{"role":"assistant","content":null,"refusal":null,"reasoning":null,
               "tool_calls":[{"type":"function","index":0,"id":"tool_fs_list_oKLlP9kxCWmOhEWCvB5L",
                "function":{"name":"fs_list","arguments":"{}"}}]}}],
             "usage":{"prompt_tokens":17,"completion_tokens":3,"total_tokens":20}}
            """);
        using var model = Model(handler);

        var turn = await model.CompleteAsync(Request(tools: [FetchSchema]));

        Assert.True(turn.RequestsTools);
        var call = Assert.Single(turn.ToolCalls);
        Assert.Equal("fs_list", call.Name);
        Assert.Equal("tool_fs_list_oKLlP9kxCWmOhEWCvB5L", call.Id);
    }

    [Fact]
    public async Task Debug_mode_still_returns_the_parsed_turn()
    {
        var options = OpenAIProviders.Custom("http://localhost:1234/v1") with { Debug = true };
        using var model = Model(StubHandler.Replying("debugged"), options);

        var turn = await model.CompleteAsync(Request());

        Assert.Equal("debugged", turn.Text);
    }

    [Fact]
    public async Task Defaults_temperature_to_0_7()
    {
        var handler = StubHandler.Replying("x");
        using var model = Model(handler);

        await model.CompleteAsync(Request());

        Assert.Equal(0.7, handler.CapturedJson.GetProperty("temperature").GetDouble(), 3);
    }

    [Fact]
    public async Task Omits_optional_generation_params_when_unset()
    {
        var handler = StubHandler.Replying("x");
        using var model = Model(handler);

        await model.CompleteAsync(Request());

        var body = handler.CapturedJson;
        Assert.False(body.TryGetProperty("top_p", out _));
        Assert.False(body.TryGetProperty("seed", out _));
        Assert.False(body.TryGetProperty("reasoning", out _));
        Assert.False(body.TryGetProperty("response_format", out _));
    }

    [Fact]
    public async Task Sends_configured_sampling_reasoning_and_response_format()
    {
        var options = OpenAIProviders.Custom("http://localhost:1234/v1") with
        {
            Temperature = 0.2,
            TopP = 0.9,
            Seed = 7,
            ReasoningEffort = "medium",
            ReasoningExclude = true,
            ResponseFormat = "json_object",
        };
        var handler = StubHandler.Replying("x");
        using var model = Model(handler, options);

        await model.CompleteAsync(Request());

        var body = handler.CapturedJson;
        Assert.Equal(0.2, body.GetProperty("temperature").GetDouble(), 3);
        Assert.Equal(0.9, body.GetProperty("top_p").GetDouble(), 3);
        Assert.Equal(7, body.GetProperty("seed").GetInt32());
        Assert.Equal("medium", body.GetProperty("reasoning").GetProperty("effort").GetString());
        Assert.True(body.GetProperty("reasoning").GetProperty("exclude").GetBoolean());
        Assert.Equal("json_object", body.GetProperty("response_format").GetProperty("type").GetString());
    }

    [Fact]
    public async Task Passes_a_response_format_object_through_verbatim()
    {
        var options = OpenAIProviders.Custom("http://localhost:1234/v1") with
        {
            ResponseFormat = """{ "type": "json_schema", "json_schema": { "name": "x" } }""",
        };
        var handler = StubHandler.Replying("x");
        using var model = Model(handler, options);

        await model.CompleteAsync(Request());

        var format = handler.CapturedJson.GetProperty("response_format");
        Assert.Equal("json_schema", format.GetProperty("type").GetString());
        Assert.Equal("x", format.GetProperty("json_schema").GetProperty("name").GetString());
    }

    [Fact]
    public async Task Sends_the_system_prompt_as_the_first_message()
    {
        var handler = StubHandler.Replying("ok");
        using var model = Model(handler);

        await model.CompleteAsync(Request(options: new AgentOptions { Model = "m", SystemPrompt = "be careful" }));

        var messages = handler.CapturedJson.GetProperty("messages");
        Assert.Equal("system", messages[0].GetProperty("role").GetString());
        Assert.Equal("be careful", messages[0].GetProperty("content").GetString());
    }

    [Fact]
    public async Task Sends_tool_results_as_tool_role_messages()
    {
        var handler = StubHandler.Replying("done");
        using var model = Model(handler);
        var call = ToolInvocation.FromJson("call_1", "http_fetch", """{"url":"https://example.com"}""");

        await model.CompleteAsync(Request([
            AgentMessage.FromUser("fetch it"),
            AgentMessage.FromAssistant(ModelTurn.OfToolCalls(call)),
            AgentMessage.FromToolResults([ToolOutcome.Ok("call_1", "HTTP 200")]),
        ]));

        var messages = handler.CapturedJson.GetProperty("messages").EnumerateArray().ToList();
        Assert.Equal("user", messages[0].GetProperty("role").GetString());

        var assistant = messages[1];
        Assert.Equal("assistant", assistant.GetProperty("role").GetString());
        Assert.Equal("call_1", assistant.GetProperty("tool_calls")[0].GetProperty("id").GetString());
        Assert.Equal(
            """{"url":"https://example.com"}""",
            assistant.GetProperty("tool_calls")[0].GetProperty("function").GetProperty("arguments").GetString());

        Assert.Equal("tool", messages[2].GetProperty("role").GetString());
        Assert.Equal("call_1", messages[2].GetProperty("tool_call_id").GetString());
        Assert.Equal("HTTP 200", messages[2].GetProperty("content").GetString());
    }

    [Fact]
    public async Task Marks_a_failed_tool_result_for_the_model()
    {
        var handler = StubHandler.Replying("ok");
        using var model = Model(handler);

        await model.CompleteAsync(Request([
            AgentMessage.FromToolResults([ToolOutcome.Error("call_1", "blocked by policy")]),
        ]));

        var content = handler.CapturedJson.GetProperty("messages")[0].GetProperty("content").GetString();
        Assert.Contains("ERROR", content);
        Assert.Contains("blocked by policy", content);
    }

    [Fact]
    public async Task Converts_tool_schemas_into_function_definitions()
    {
        var handler = StubHandler.Replying("ok");
        using var model = Model(handler);

        await model.CompleteAsync(Request(tools: [FetchSchema]));

        var function = handler.CapturedJson.GetProperty("tools")[0].GetProperty("function");
        Assert.Equal("http_fetch", function.GetProperty("name").GetString());

        var parameters = function.GetProperty("parameters");
        Assert.Equal("object", parameters.GetProperty("type").GetString());
        Assert.True(parameters.GetProperty("properties").TryGetProperty("url", out _));
        Assert.Equal("url", parameters.GetProperty("required")[0].GetString());
        Assert.Equal("auto", handler.CapturedJson.GetProperty("tool_choice").GetString());
    }

    [Fact]
    public async Task Omits_the_tools_field_when_no_tools_are_registered()
    {
        var handler = StubHandler.Replying("ok");
        using var model = Model(handler);

        await model.CompleteAsync(Request());

        Assert.False(handler.CapturedJson.TryGetProperty("tools", out _));
    }

    [Fact]
    public async Task Uses_max_tokens_for_compatible_servers()
    {
        var handler = StubHandler.Replying("ok");
        using var model = Model(handler, OpenAIProviders.Ollama("http://localhost:11434/v1"));

        await model.CompleteAsync(Request(options: new AgentOptions { Model = "llama3", MaxTokens = 4096 }));

        Assert.Equal(4096, handler.CapturedJson.GetProperty("max_tokens").GetInt32());
        Assert.False(handler.CapturedJson.TryGetProperty("max_completion_tokens", out _));
        Assert.False(handler.CapturedJson.TryGetProperty("reasoning_effort", out _));
    }

    [Fact]
    public async Task Uses_max_completion_tokens_and_effort_for_openai()
    {
        var handler = StubHandler.Replying("ok");
        using var model = Model(handler, OpenAIProviders.OpenAI("sk-test"));

        await model.CompleteAsync(Request(options: new AgentOptions
        {
            Model = "some-model",
            MaxTokens = 4096,
            Effort = ReasoningEffort.Low,
        }));

        Assert.Equal(4096, handler.CapturedJson.GetProperty("max_completion_tokens").GetInt32());
        Assert.False(handler.CapturedJson.TryGetProperty("max_tokens", out _));
        Assert.Equal("low", handler.CapturedJson.GetProperty("reasoning_effort").GetString());
        Assert.Equal("Bearer sk-test", handler.CapturedRequest!.Headers.Authorization!.ToString());
    }

    [Fact]
    public async Task Sends_no_authorization_header_for_a_local_server()
    {
        var handler = StubHandler.Replying("ok");
        using var model = Model(handler, OpenAIProviders.LlamaCpp());

        await model.CompleteAsync(Request());

        Assert.Null(handler.CapturedRequest!.Headers.Authorization);
    }

    [Fact]
    public async Task Surfaces_an_http_failure_with_the_body()
    {
        var handler = new StubHandler("""{"error":{"message":"model not found"}}""", HttpStatusCode.NotFound);
        using var model = Model(handler);

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => model.CompleteAsync(Request()));

        Assert.Contains("404", ex.Message);
        Assert.Contains("model not found", ex.Message);
    }

    [Fact]
    public async Task Surfaces_an_error_returned_with_a_200()
    {
        var handler = new StubHandler("""{"error":{"message":"context length exceeded"}}""");
        using var model = Model(handler);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => model.CompleteAsync(Request()));

        Assert.Contains("context length exceeded", ex.Message);
    }

    [Fact]
    public async Task Survives_malformed_tool_arguments()
    {
        var handler = new StubHandler("""
            {
              "choices": [ {
                "message": {
                  "role": "assistant",
                  "tool_calls": [ {
                    "id": "call_1",
                    "function": { "name": "http_fetch", "arguments": "not json at all" }
                  } ]
                },
                "finish_reason": "tool_calls"
              } ]
            }
            """);
        using var model = Model(handler);

        var turn = await model.CompleteAsync(Request(tools: [FetchSchema]));

        var call = Assert.Single(turn.ToolCalls);
        Assert.Equal(JsonValueKind.Object, call.Input.ValueKind);
        Assert.Equal("not json at all", call.GetString("_raw"));
    }

    [Fact]
    public async Task Adds_the_configured_extra_headers()
    {
        var handler = StubHandler.Replying("ok");
        using var model = Model(handler, OpenAIProviders.OpenRouter("sk-or", "CherubTest"));

        await model.CompleteAsync(Request());

        Assert.Equal("CherubTest", handler.CapturedRequest!.Headers.GetValues("X-Title").Single());
    }

    [Fact]
    public async Task OpenRouter_defaults_the_x_title_to_Cherub()
    {
        var handler = StubHandler.Replying("ok");
        using var model = Model(handler, OpenAIProviders.OpenRouter("sk-or"));

        await model.CompleteAsync(Request());

        Assert.Equal("Cherub", handler.CapturedRequest!.Headers.GetValues("X-Title").Single());
    }

    [Fact]
    public async Task Reports_token_usage_from_the_response()
    {
        var handler = new StubHandler("""
            {
              "choices": [ { "message": { "role": "assistant", "content": "hi" }, "finish_reason": "stop" } ],
              "usage": { "prompt_tokens": 12, "completion_tokens": 7, "cost": 0.0003 }
            }
            """);
        using var model = Model(handler);

        var turn = await model.CompleteAsync(Request());

        Assert.Equal(12, turn.Usage!.InputTokens);
        Assert.Equal(7, turn.Usage.OutputTokens);
        Assert.Equal(0.0003m, turn.Usage.Cost);
    }

    [Fact]
    public async Task A_response_without_usage_yields_no_usage()
    {
        using var model = Model(StubHandler.Replying("hi"));

        var turn = await model.CompleteAsync(Request());

        Assert.Null(turn.Usage);
    }
}
