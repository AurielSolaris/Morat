using Cherub.Config;
using Cherub.Config.Jsonx;

namespace Cherub.Config.Tests;

public class ConfigLoaderTests
{
    [Fact]
    public void Reads_every_top_level_setting()
    {
        var config = ConfigLoader.Load("""
            {
              // the backend
              "provider": "openrouter",
              "model": "some/model",
              "baseUrl": "https://example.com/v1",
              "apiKeyEnv": "MY_KEY",
              "effort": "xhigh",
              "maxTokens": 8000,
              "maxIterations": 5,
              "thinking": false,
            }
            """);

        Assert.Equal("openrouter", config.Provider);
        Assert.Equal("some/model", config.Model);
        Assert.Equal("https://example.com/v1", config.BaseUrl);
        Assert.Equal("MY_KEY", config.ApiKeyEnv);
        Assert.Equal("xhigh", config.Effort);
        Assert.Equal(8000, config.MaxTokens);
        Assert.Equal(5, config.MaxIterations);
        Assert.False(config.Thinking);
    }

    [Fact]
    public void Reads_the_workspace_section()
    {
        var config = ConfigLoader.Load("""{ "workspace": { "staged": false } }""");

        Assert.False(config.Workspace.Staged);
    }

    [Fact]
    public void An_absent_workspace_section_decides_nothing()
    {
        // Null, not false: the default lives in RuntimeConfiguration, not in the parser.
        Assert.Null(ConfigLoader.Load("{}").Workspace.Staged);
    }

    [Fact]
    public void Reads_the_shomer_section()
    {
        var config = ConfigLoader.Load("""
            {
              "shomer": {
                "consentTimeoutSeconds": 45,
                "alwaysAllow": ["fs_write", "shell_run:git"],
                "shell": true,
                "shellTimeoutSeconds": 120
              }
            }
            """);

        Assert.Equal(45, config.Shomer.ConsentTimeoutSeconds);
        Assert.Equal(["fs_write", "shell_run:git"], config.Shomer.AlwaysAllow);
        Assert.True(config.Shomer.Shell);
        Assert.Equal(120, config.Shomer.ShellTimeoutSeconds);
    }

    [Fact]
    public void An_absent_shomer_section_grants_nothing_and_enables_nothing()
    {
        var config = ConfigLoader.Load("{}");

        Assert.Empty(config.Shomer.AlwaysAllow);
        Assert.Null(config.Shomer.Shell);
        Assert.Null(config.Shomer.ConsentTimeoutSeconds);
    }

    [Fact]
    public void Reads_the_http_section()
    {
        var config = ConfigLoader.Load("""
            {
              "http": {
                "maxResponseBytes": 4096,
                "timeoutSeconds": 15,
                "allowPrivateNetwork": true,
                "allowedHosts": ["example.com", "api.example.com"]
              }
            }
            """);

        Assert.Equal(4096, config.Http.MaxResponseBytes);
        Assert.Equal(15, config.Http.TimeoutSeconds);
        Assert.True(config.Http.AllowPrivateNetwork);
        Assert.Equal(["example.com", "api.example.com"], config.Http.AllowedHosts);
    }

    [Fact]
    public void An_absent_setting_stays_null_so_defaults_apply()
    {
        var config = ConfigLoader.Load("""{ "provider": "ollama" }""");

        Assert.Null(config.Model);
        Assert.Null(config.MaxTokens);
        Assert.Null(config.Http.TimeoutSeconds);
        Assert.Empty(config.Http.AllowedHosts);
    }

    [Fact]
    public void A_later_jsonl_line_overrides_an_earlier_one()
    {
        var config = ConfigLoader.Load("""
            { "provider": "ollama", "model": "first" }
            { "model": "second" }
            """);

        Assert.Equal("ollama", config.Provider);
        Assert.Equal("second", config.Model);
    }

    [Fact]
    public void A_syntax_error_names_the_file()
    {
        var ex = Assert.Throws<JsonxException>(() => ConfigLoader.Load("{ oops"));

        Assert.Contains(ConfigPaths.UserConfigFileName, ex.Message);
    }

    [Fact]
    public void A_missing_file_loads_as_empty_configuration()
    {
        using var workspace = new TempWorkspace();

        var config = ConfigLoader.LoadOrDefault(workspace.Paths);

        Assert.Null(config.Provider);
    }
}
