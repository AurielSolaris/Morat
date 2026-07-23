using Cherub.Config;

namespace Cherub.Config.Tests;

public class ConfigModelWriterTests
{
    [Fact]
    public void Surgical_edit_replaces_only_the_model_value()
    {
        var text = """
            {
              "provider": "openrouter",
              "model": "old-model",
              "apiKeyEnv": "OPENROUTER_API_KEY",
            }
            """;

        var updated = ConfigModelWriter.TrySurgicalEdit(text, "moonshotai/kimi-k2.5");

        Assert.NotNull(updated);
        Assert.Contains("\"model\": \"moonshotai/kimi-k2.5\"", updated);
        Assert.DoesNotContain("old-model", updated);
        // Everything else — including the provider and key var — is untouched.
        Assert.Contains("\"provider\": \"openrouter\"", updated);
        Assert.Contains("OPENROUTER_API_KEY", updated);
    }

    [Fact]
    public void Surgical_edit_preserves_comments()
    {
        var text = "// keep me\n{ \"provider\": \"openrouter\", \"model\": \"a\" }\n";

        var updated = ConfigModelWriter.TrySurgicalEdit(text, "b");

        Assert.StartsWith("// keep me", updated);
    }

    [Fact]
    public void Surgical_edit_targets_the_last_model_key_so_jsonl_overrides_win()
    {
        var text = "{ \"model\": \"first\" }\n{ \"model\": \"second\" }\n";

        var updated = ConfigModelWriter.TrySurgicalEdit(text, "third");

        Assert.Contains("\"model\": \"first\"", updated);
        Assert.Contains("\"model\": \"third\"", updated);
        Assert.DoesNotContain("second", updated);
    }

    [Fact]
    public void Surgical_edit_returns_null_when_there_is_no_model_key()
    {
        Assert.Null(ConfigModelWriter.TrySurgicalEdit("{ \"provider\": \"anthropic\" }", "x"));
    }

    [Fact]
    public void Does_not_match_a_similarly_named_key()
    {
        // "some_model" must not be mistaken for "model".
        Assert.Null(ConfigModelWriter.TrySurgicalEdit("{ \"some_model\": \"x\" }", "y"));
    }

    [Fact]
    public void SetModel_persists_and_keeps_the_provider()
    {
        using var workspace = new TempWorkspace();
        workspace.WriteConfig("""
            {
              "provider": "openrouter",
              "model": "old",
              "apiKeyEnv": "OPENROUTER_API_KEY",
            }
            """);

        ConfigModelWriter.SetModel(workspace.Paths, "new/model");

        var reloaded = ConfigLoader.Load(File.ReadAllText(workspace.Paths.UserConfig));
        Assert.Equal("new/model", reloaded.Model);
        Assert.Equal("openrouter", reloaded.Provider);
        Assert.Equal("OPENROUTER_API_KEY", reloaded.ApiKeyEnv);
    }

    [Fact]
    public void SetModel_adds_a_model_when_none_was_present()
    {
        using var workspace = new TempWorkspace();
        workspace.WriteConfig("""{ "provider": "anthropic", "anthropicAuth": "explicit" }""");

        ConfigModelWriter.SetModel(workspace.Paths, "claude-opus-4-8");

        var reloaded = ConfigLoader.Load(File.ReadAllText(workspace.Paths.UserConfig));
        Assert.Equal("claude-opus-4-8", reloaded.Model);
        Assert.Equal("anthropic", reloaded.Provider);
        Assert.Equal("explicit", reloaded.AnthropicAuth);
    }

    [Fact]
    public void SetModel_regenerates_env_cfg_in_sync()
    {
        using var workspace = new TempWorkspace();
        workspace.WriteConfig("""{ "provider": "openrouter", "model": "old" }""");

        ConfigModelWriter.SetModel(workspace.Paths, "fresh");

        Assert.Equal(EnvHealth.Healthy, EnvRepair.Check(workspace.Paths));
        Assert.Contains("CHERUB_MODEL=fresh", File.ReadAllText(workspace.Paths.EnvConfig));
    }

    [Fact]
    public void The_full_rewrite_fallback_keeps_the_http_section()
    {
        using var workspace = new TempWorkspace();
        // No model key forces the fallback rewrite; http must survive it.
        workspace.WriteConfig("""{ "provider": "openrouter", "http": { "timeoutSeconds": 12, "allowedHosts": ["a.test"] } }""");

        ConfigModelWriter.SetModel(workspace.Paths, "x/y");

        var reloaded = ConfigLoader.Load(File.ReadAllText(workspace.Paths.UserConfig));
        Assert.Equal("x/y", reloaded.Model);
        Assert.Equal(12, reloaded.Http.TimeoutSeconds);
        Assert.Equal(["a.test"], reloaded.Http.AllowedHosts);
    }
}
