using Cherub.Config;

namespace Cherub.Config.Tests;

public class ConfigWriterTests
{
    [Fact]
    public void Round_trips_through_the_loader()
    {
        var config = new CherubConfig
        {
            Provider = "openrouter",
            Model = "vendor/model",
            ApiKeyEnv = "MY_KEY",
            AnthropicAuth = "explicit",
            Effort = "high",
            MaxTokens = 8000,
            Thinking = false,
        };

        var reloaded = ConfigLoader.Load(ConfigWriter.ToConfigText(config));

        Assert.Equal("openrouter", reloaded.Provider);
        Assert.Equal("vendor/model", reloaded.Model);
        Assert.Equal("MY_KEY", reloaded.ApiKeyEnv);
        Assert.Equal("explicit", reloaded.AnthropicAuth);
        Assert.Equal("high", reloaded.Effort);
        Assert.Equal(8000, reloaded.MaxTokens);
        Assert.False(reloaded.Thinking);
    }

    [Fact]
    public void Omits_fields_that_were_not_set()
    {
        var text = ConfigWriter.ToConfigText(new CherubConfig { Provider = "anthropic" });

        Assert.Contains("\"provider\"", text);
        Assert.DoesNotContain("\"model\"", text);
        Assert.DoesNotContain("\"apiKeyEnv\"", text);
    }

    [Fact]
    public void States_that_no_key_is_stored()
    {
        var text = ConfigWriter.ToConfigText(new CherubConfig { Provider = "openai", ApiKeyEnv = "OPENAI_API_KEY" });

        Assert.Contains("No API key is stored", text);
        Assert.Contains("OPENAI_API_KEY", text);
    }

    [Fact]
    public void Round_trips_the_http_section()
    {
        var config = new CherubConfig
        {
            Provider = "anthropic",
            Http = new HttpToolConfig
            {
                TimeoutSeconds = 12,
                AllowPrivateNetwork = true,
                AllowedHosts = ["a.test", "b.test"],
            },
        };

        var reloaded = ConfigLoader.Load(ConfigWriter.ToConfigText(config));

        Assert.Equal(12, reloaded.Http.TimeoutSeconds);
        Assert.True(reloaded.Http.AllowPrivateNetwork);
        Assert.Equal(["a.test", "b.test"], reloaded.Http.AllowedHosts);
    }

    [Fact]
    public void Round_trips_sampling_and_reasoning()
    {
        var config = new CherubConfig
        {
            Provider = "openrouter",
            Temperature = 0.7,
            TopP = 0.9,
            Seed = 42,
            AppUrl = "https://example.com",
            ResponseFormat = "json_object",
            Reasoning = new ReasoningConfig { Effort = "high", MaxTokens = 2048, Exclude = true },
        };

        var reloaded = ConfigLoader.Load(ConfigWriter.ToConfigText(config));

        Assert.Equal(0.7, reloaded.Temperature);
        Assert.Equal(0.9, reloaded.TopP);
        Assert.Equal(42, reloaded.Seed);
        Assert.Equal("https://example.com", reloaded.AppUrl);
        Assert.Equal("json_object", reloaded.ResponseFormat);
        Assert.Equal("high", reloaded.Reasoning.Effort);
        Assert.Equal(2048, reloaded.Reasoning.MaxTokens);
        Assert.True(reloaded.Reasoning.Exclude);
    }

    [Fact]
    public void An_empty_config_writes_a_valid_empty_object()
    {
        var text = ConfigWriter.ToConfigText(new CherubConfig());

        var reloaded = ConfigLoader.Load(text);
        Assert.Null(reloaded.Provider);
    }

    [Fact]
    public void Write_creates_the_file_atomically_with_no_temp_left_behind()
    {
        using var workspace = new TempWorkspace();

        ConfigWriter.Write(workspace.Paths, new CherubConfig { Provider = "anthropic" });

        Assert.True(File.Exists(workspace.Paths.UserConfig));
        Assert.Empty(Directory.GetFiles(workspace.Paths.Root, "*.tmp"));
    }
}
