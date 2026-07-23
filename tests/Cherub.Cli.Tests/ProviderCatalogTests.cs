using Cherub.Anthropic.Auth;
using Cherub.Config;

namespace Cherub.Cli.Tests;

public class ProviderCatalogTests
{
    private static SettingsResolver Settings(
        Dictionary<string, string>? env = null,
        Dictionary<string, string>? process = null) =>
        new(new EnvConfig(env ?? [], null),
            key => process is not null && process.TryGetValue(key, out var v) ? v : null);

    [Fact]
    public void Anthropic_defaults_to_explicit_mode()
    {
        Assert.Equal(AnthropicAuthMode.Explicit, ProviderCatalog.AnthropicMode(Settings()));
    }

    [Fact]
    public void Anthropic_mode_reads_the_setting_case_insensitively()
    {
        var settings = Settings(env: new() { ["CHERUB_ANTHROPIC_AUTH"] = "CLI" });

        Assert.Equal(AnthropicAuthMode.Cli, ProviderCatalog.AnthropicMode(settings));
    }

    [Fact]
    public void Explicit_anthropic_without_a_key_fails_fast_and_names_the_fix()
    {
        var settings = Settings();

        var ex = Assert.Throws<InvalidOperationException>(() => ProviderCatalog.Create("anthropic", settings));

        Assert.Contains("does not use ambient credentials", ex.Message);
        Assert.Contains("ANTHROPIC_API_KEY", ex.Message);
        Assert.Contains("anthropicAuth", ex.Message);
    }

    [Fact]
    public void Explicit_anthropic_with_a_key_constructs()
    {
        var settings = Settings(process: new() { ["ANTHROPIC_API_KEY"] = "sk-ant-value" });

        var model = ProviderCatalog.Create("anthropic", settings);

        Assert.NotNull(model);
    }

    [Fact]
    public void Cli_anthropic_with_an_ant_login_constructs()
    {
        var settings = Settings(env: new() { ["CHERUB_ANTHROPIC_AUTH"] = "cli" });

        var model = ProviderCatalog.Create("anthropic", settings, cliCredentialPresent: () => true);

        Assert.NotNull(model);
    }

    [Fact]
    public void Cli_anthropic_without_any_credential_fails_fast()
    {
        var settings = Settings(env: new() { ["CHERUB_ANTHROPIC_AUTH"] = "cli" });

        var ex = Assert.Throws<InvalidOperationException>(
            () => ProviderCatalog.Create("anthropic", settings, cliCredentialPresent: () => false));

        Assert.Contains("Claude Code", ex.Message);
        Assert.Contains("explicit", ex.Message);
    }

    [Fact]
    public void Cli_anthropic_with_an_explicit_key_uses_it_without_an_ant_login()
    {
        var settings = Settings(
            env: new() { ["CHERUB_ANTHROPIC_AUTH"] = "cli" },
            process: new() { ["ANTHROPIC_API_KEY"] = "sk-ant-value" });

        // A key is present, so the ant-login check must not even be consulted.
        var model = ProviderCatalog.Create("anthropic", settings, cliCredentialPresent: () => false);

        Assert.NotNull(model);
    }

    [Fact]
    public void An_unknown_provider_is_rejected_by_create_and_resolve_model()
    {
        var settings = Settings();

        Assert.Throws<InvalidOperationException>(() => ProviderCatalog.Create("bogus", settings));
        Assert.Throws<InvalidOperationException>(() => ProviderCatalog.ResolveModel("bogus", settings));
    }

    [Fact]
    public void A_non_anthropic_provider_requires_a_model()
    {
        var settings = Settings();

        var ex = Assert.Throws<InvalidOperationException>(() => ProviderCatalog.ResolveModel("openai", settings));

        Assert.Contains("model", ex.Message);
    }

    [Fact]
    public void Anthropic_falls_back_to_its_default_model()
    {
        Assert.Equal(
            Core.Agents.AgentOptions.DefaultModel,
            ProviderCatalog.ResolveModel("anthropic", Settings()));
    }
}
