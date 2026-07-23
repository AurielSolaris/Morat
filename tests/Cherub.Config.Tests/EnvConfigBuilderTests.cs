using Cherub.Config;

namespace Cherub.Config.Tests;

public class EnvConfigBuilderTests
{
    [Fact]
    public void Projects_settings_onto_cherub_variable_names()
    {
        var config = new CherubConfig
        {
            Provider = "ollama",
            Model = "llama3.1",
            BaseUrl = "http://localhost:11434/v1",
            Effort = "medium",
            MaxTokens = 4096,
            MaxIterations = 6,
            Thinking = false,
        };

        var env = EnvConfigBuilder.Build(config, "source").Values;

        Assert.Equal("ollama", env["CHERUB_PROVIDER"]);
        Assert.Equal("llama3.1", env["CHERUB_MODEL"]);
        Assert.Equal("http://localhost:11434/v1", env["CHERUB_BASE_URL"]);
        Assert.Equal("medium", env["CHERUB_EFFORT"]);
        Assert.Equal("4096", env["CHERUB_MAX_TOKENS"]);
        Assert.Equal("6", env["CHERUB_MAX_ITERATIONS"]);
        Assert.Equal("false", env["CHERUB_THINKING"]);
    }

    [Fact]
    public void Projects_sampling_and_reasoning_with_invariant_numbers()
    {
        var config = new CherubConfig
        {
            Temperature = 0.7,
            TopP = 0.9,
            Seed = 5,
            AppUrl = "https://example.com",
            ResponseFormat = "json_object",
            Reasoning = new ReasoningConfig { Effort = "high", MaxTokens = 2048, Exclude = true },
        };

        var env = EnvConfigBuilder.Build(config, "source").Values;

        Assert.Equal("0.7", env["CHERUB_TEMPERATURE"]);  // invariant: a dot, never a comma
        Assert.Equal("0.9", env["CHERUB_TOP_P"]);
        Assert.Equal("5", env["CHERUB_SEED"]);
        Assert.Equal("https://example.com", env["CHERUB_APP_URL"]);
        Assert.Equal("json_object", env["CHERUB_RESPONSE_FORMAT"]);
        Assert.Equal("high", env["CHERUB_REASONING_EFFORT"]);
        Assert.Equal("2048", env["CHERUB_REASONING_MAX_TOKENS"]);
        Assert.Equal("true", env["CHERUB_REASONING_EXCLUDE"]);
    }

    [Fact]
    public void Projects_the_http_section()
    {
        var config = new CherubConfig
        {
            Http = new HttpToolConfig
            {
                MaxResponseBytes = 1024,
                TimeoutSeconds = 12,
                AllowPrivateNetwork = true,
                AllowedHosts = ["a.test", "b.test"],
            },
        };

        var env = EnvConfigBuilder.Build(config, "source").Values;

        Assert.Equal("1024", env["CHERUB_HTTP_MAX_RESPONSE_BYTES"]);
        Assert.Equal("12", env["CHERUB_HTTP_TIMEOUT_SECONDS"]);
        Assert.Equal("true", env["CHERUB_HTTP_ALLOW_PRIVATE_NETWORK"]);
        Assert.Equal("a.test,b.test", env["CHERUB_HTTP_ALLOWED_HOSTS"]);
    }

    [Fact]
    public void Absent_settings_produce_no_key_at_all()
    {
        var env = EnvConfigBuilder.Build(new CherubConfig { Provider = "openai" }, "source").Values;

        Assert.False(env.ContainsKey("CHERUB_MODEL"));
        Assert.False(env.ContainsKey("CHERUB_HTTP_ALLOWED_HOSTS"));
    }

    [Fact]
    public void Records_the_api_key_variable_name_but_never_a_key()
    {
        var env = EnvConfigBuilder.Build(new CherubConfig { ApiKeyEnv = "MY_KEY" }, "source");

        Assert.Equal("MY_KEY", env.Values["CHERUB_API_KEY_ENV"]);
        Assert.DoesNotContain(env.Values, pair => pair.Key == "CHERUB_API_KEY");
    }

    [Fact]
    public void The_hash_tracks_the_source_text()
    {
        Assert.Equal(EnvConfigBuilder.Hash("same"), EnvConfigBuilder.Hash("same"));
        Assert.NotEqual(EnvConfigBuilder.Hash("one"), EnvConfigBuilder.Hash("two"));
    }
}
