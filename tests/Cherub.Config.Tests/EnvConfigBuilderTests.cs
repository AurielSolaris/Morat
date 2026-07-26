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
    public void Carries_the_workspace_section_across()
    {
        var config = new CherubConfig { Workspace = new WorkspaceConfig { Staged = false } };

        Assert.Equal("false", EnvConfigBuilder.Build(config, "source").Values["CHERUB_STAGED"]);
    }

    [Fact]
    public void Carries_the_shomer_section_across()
    {
        var config = new CherubConfig
        {
            Shomer = new ShomerToolConfig
            {
                ConsentTimeoutSeconds = 45,
                AlwaysAllow = ["fs_write", "shell_run:git"],
                Shell = true,
                ShellTimeoutSeconds = 120,
            },
        };

        var env = EnvConfigBuilder.Build(config, "source").Values;

        Assert.Equal("45", env["CHERUB_CONSENT_TIMEOUT_SECONDS"]);
        Assert.Equal("fs_write,shell_run:git", env["CHERUB_ALWAYS_ALLOW"]);
        Assert.Equal("true", env["CHERUB_SHELL"]);
        Assert.Equal("120", env["CHERUB_SHELL_TIMEOUT_SECONDS"]);
    }

    [Fact]
    public void Grants_survive_a_regenerated_env_because_they_live_in_config()
    {
        // Nothing may exist only in env.cfg: a repair would silently revoke the operator's
        // standing permissions, and they would never know they were being asked again.
        var config = new CherubConfig { Shomer = new ShomerToolConfig { AlwaysAllow = ["fs_edit"] } };

        Assert.Equal("fs_edit", EnvConfigBuilder.Build(config, "source").Values["CHERUB_ALWAYS_ALLOW"]);
    }

    [Fact]
    public void Absent_settings_produce_no_key_at_all()
    {
        var env = EnvConfigBuilder.Build(new CherubConfig { Provider = "openai" }, "source").Values;

        Assert.False(env.ContainsKey("CHERUB_MODEL"));
        Assert.False(env.ContainsKey("CHERUB_HTTP_ALLOWED_HOSTS"));
        Assert.False(env.ContainsKey("CHERUB_ALWAYS_ALLOW"));
        Assert.False(env.ContainsKey("CHERUB_SHELL"));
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
