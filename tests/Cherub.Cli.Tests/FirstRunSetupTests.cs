using Cherub.Config;

namespace Cherub.Cli.Tests;

public class FirstRunSetupTests : IDisposable
{
    private readonly ConfigPaths _paths;

    public FirstRunSetupTests()
    {
        _paths = new ConfigPaths(Directory.CreateTempSubdirectory("cherub-cli-test-").FullName);
    }

    public void Dispose()
    {
        try { Directory.Delete(_paths.Root, recursive: true); } catch (IOException) { }
    }

    private CherubConfig WrittenConfig() => ConfigLoader.Load(File.ReadAllText(_paths.UserConfig));

    private static Func<string, string?> NoEnv => _ => null;

    [Fact]
    public void Is_needed_only_when_config_is_absent()
    {
        Assert.True(FirstRunSetup.IsNeeded(_paths));

        File.WriteAllText(_paths.UserConfig, "{}");
        Assert.False(FirstRunSetup.IsNeeded(_paths));
    }

    [Fact]
    public void Anthropic_with_an_api_key_variable_writes_explicit_mode()
    {
        // provider (blank = anthropic), model (blank = default), auth choice 1, key var (blank = default)
        var console = new FakeConsole("", "", "1", "");

        Assert.True(FirstRunSetup.Run(_paths, console, NoEnv));

        var config = WrittenConfig();
        Assert.Equal("anthropic", config.Provider);
        Assert.Null(config.Model);
        Assert.Equal("explicit", config.AnthropicAuth);
        Assert.Equal("ANTHROPIC_API_KEY", config.ApiKeyEnv);

        // The closing message points the user at `cherub auth` before the first prompt.
        Assert.Contains(console.Notices, n => n.Contains("cherub auth"));
    }

    [Fact]
    public void Anthropic_choosing_the_cli_login_writes_cli_mode_and_no_key_var()
    {
        var console = new FakeConsole("anthropic", "", "2");

        Assert.True(FirstRunSetup.Run(_paths, console, NoEnv, antLoginPresent: () => true));

        var config = WrittenConfig();
        Assert.Equal("cli", config.AnthropicAuth);
        Assert.Null(config.ApiKeyEnv);
    }

    [Fact]
    public void Choosing_the_cli_login_with_no_ant_login_warns_but_still_writes()
    {
        var console = new FakeConsole("anthropic", "", "2");

        Assert.True(FirstRunSetup.Run(_paths, console, NoEnv, antLoginPresent: () => false));

        Assert.Contains(console.Errors, e => e.Contains("Claude Code"));
        Assert.Equal("cli", WrittenConfig().AnthropicAuth);
    }

    [Fact]
    public void A_custom_api_key_variable_name_is_stored_but_never_a_key()
    {
        var console = new FakeConsole("openai", "gpt-x", "MY_OPENAI_KEY");

        Assert.True(FirstRunSetup.Run(_paths, console, NoEnv));

        var config = WrittenConfig();
        Assert.Equal("openai", config.Provider);
        Assert.Equal("gpt-x", config.Model);
        Assert.Equal("MY_OPENAI_KEY", config.ApiKeyEnv);

        // The written file must not contain a secret — only the variable name.
        var text = File.ReadAllText(_paths.UserConfig);
        Assert.Contains("MY_OPENAI_KEY", text);
        Assert.DoesNotContain("sk-", text);
    }

    [Fact]
    public void An_unset_key_variable_is_flagged_but_still_written()
    {
        var console = new FakeConsole("openai", "gpt-x", "MY_KEY");

        FirstRunSetup.Run(_paths, console, _ => null);

        Assert.Contains(console.Notices, n => n.Contains("MY_KEY") && n.Contains("isn't set"));
        Assert.Equal("MY_KEY", WrittenConfig().ApiKeyEnv);
    }

    [Fact]
    public void A_set_key_variable_is_not_flagged()
    {
        var console = new FakeConsole("openai", "gpt-x", "MY_KEY");

        FirstRunSetup.Run(_paths, console, name => name == "MY_KEY" ? "sk-value" : null);

        Assert.DoesNotContain(console.Notices, n => n.Contains("isn't set"));
    }

    [Fact]
    public void An_ollama_setup_asks_for_a_base_url_and_no_key()
    {
        var console = new FakeConsole("ollama", "llama3.1", "");

        Assert.True(FirstRunSetup.Run(_paths, console, NoEnv));

        var config = WrittenConfig();
        Assert.Equal("ollama", config.Provider);
        Assert.Equal("llama3.1", config.Model);
        Assert.Equal("http://localhost:11434/v1", config.BaseUrl);
        Assert.Null(config.ApiKeyEnv);
    }

    [Fact]
    public void An_unknown_provider_is_rejected_and_re_asked()
    {
        var console = new FakeConsole("nonsense", "anthropic", "", "1", "");

        Assert.True(FirstRunSetup.Run(_paths, console, NoEnv));

        Assert.Contains(console.Errors, e => e.Contains("nonsense"));
        Assert.Equal("anthropic", WrittenConfig().Provider);
    }

    [Fact]
    public void A_required_model_is_re_asked_until_supplied()
    {
        var console = new FakeConsole("openai", "", "  ", "gpt-x", "MY_KEY");

        Assert.True(FirstRunSetup.Run(_paths, console, NoEnv));

        Assert.Contains(console.Errors, e => e.Contains("required"));
        Assert.Equal("gpt-x", WrittenConfig().Model);
    }

    [Fact]
    public void A_non_interactive_terminal_does_not_prompt_and_writes_nothing()
    {
        var console = new FakeConsole { IsInteractive = false };

        Assert.False(FirstRunSetup.Run(_paths, console, NoEnv));

        Assert.Empty(console.Questions);
        Assert.False(File.Exists(_paths.UserConfig));
        Assert.Contains(console.Errors, e => e.Contains("can't prompt"));
    }
}
