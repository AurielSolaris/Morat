using Cherub.Config;

namespace Cherub.Config.Tests;

public class SettingsResolverTests
{
    private static SettingsResolver Resolver(
        Dictionary<string, string>? env = null,
        Dictionary<string, string>? process = null) =>
        new(new EnvConfig(env ?? [], null), key => process is not null && process.TryGetValue(key, out var v) ? v : null);

    [Fact]
    public void Reads_a_value_from_the_generated_env_file()
    {
        var settings = Resolver(env: new() { ["CHERUB_MODEL"] = "from-file" });

        Assert.Equal("from-file", settings.Get("CHERUB_MODEL"));
    }

    [Fact]
    public void The_process_environment_wins()
    {
        var settings = Resolver(
            env: new() { ["CHERUB_MODEL"] = "from-file" },
            process: new() { ["CHERUB_MODEL"] = "from-shell" });

        Assert.Equal("from-shell", settings.Get("CHERUB_MODEL"));
    }

    [Fact]
    public void GetDouble_parses_a_dot_decimal_regardless_of_locale()
    {
        var settings = Resolver(env: new() { ["CHERUB_TEMPERATURE"] = "0.35" });

        Assert.Equal(0.35, settings.GetDouble("CHERUB_TEMPERATURE"));
        Assert.Null(settings.GetDouble("CHERUB_MISSING"));
    }

    [Fact]
    public void GetIntOrNull_and_GetBoolOrNull_return_null_when_absent()
    {
        var settings = Resolver(env: new() { ["CHERUB_SEED"] = "42", ["CHERUB_REASONING_EXCLUDE"] = "true" });

        Assert.Equal(42, settings.GetIntOrNull("CHERUB_SEED"));
        Assert.True(settings.GetBoolOrNull("CHERUB_REASONING_EXCLUDE"));
        Assert.Null(settings.GetIntOrNull("CHERUB_MISSING"));
        Assert.Null(settings.GetBoolOrNull("CHERUB_MISSING"));
    }

    [Fact]
    public void An_empty_environment_variable_does_not_mask_the_file()
    {
        var settings = Resolver(
            env: new() { ["CHERUB_MODEL"] = "from-file" },
            process: new() { ["CHERUB_MODEL"] = "   " });

        Assert.Equal("from-file", settings.Get("CHERUB_MODEL"));
    }

    [Fact]
    public void Falls_back_when_nothing_is_set()
    {
        Assert.Equal("default", Resolver().Get("CHERUB_MODEL", "default"));
        Assert.Equal(7, Resolver().GetInt("CHERUB_MAX_TOKENS", 7));
        Assert.True(Resolver().GetBool("CHERUB_THINKING", true));
        Assert.Empty(Resolver().GetList("CHERUB_HTTP_ALLOWED_HOSTS"));
    }

    [Fact]
    public void Parses_typed_values()
    {
        var settings = Resolver(env: new()
        {
            ["CHERUB_MAX_TOKENS"] = "1234",
            ["CHERUB_THINKING"] = "false",
            ["CHERUB_HTTP_ALLOWED_HOSTS"] = "a.test, b.test ,",
        });

        Assert.Equal(1234, settings.GetInt("CHERUB_MAX_TOKENS", 0));
        Assert.False(settings.GetBool("CHERUB_THINKING", true));
        Assert.Equal(["a.test", "b.test"], settings.GetList("CHERUB_HTTP_ALLOWED_HOSTS"));
    }

    [Fact]
    public void An_unparseable_value_falls_back_rather_than_throwing()
    {
        var settings = Resolver(env: new() { ["CHERUB_MAX_TOKENS"] = "lots" });

        Assert.Equal(99, settings.GetInt("CHERUB_MAX_TOKENS", 99));
    }

    [Fact]
    public void Reads_the_api_key_from_the_variable_config_nominated()
    {
        var settings = Resolver(
            env: new() { ["CHERUB_API_KEY_ENV"] = "MY_VENDOR_KEY" },
            process: new() { ["MY_VENDOR_KEY"] = "sk-secret" });

        Assert.Equal("sk-secret", settings.ResolveApiKey());
    }

    [Fact]
    public void Falls_back_to_cherub_api_key()
    {
        var settings = Resolver(process: new() { ["CHERUB_API_KEY"] = "sk-direct" });

        Assert.Equal("sk-direct", settings.ResolveApiKey());
    }

    [Fact]
    public void A_nominated_variable_that_is_unset_falls_back()
    {
        var settings = Resolver(
            env: new() { ["CHERUB_API_KEY_ENV"] = "NOT_SET" },
            process: new() { ["CHERUB_API_KEY"] = "sk-direct" });

        Assert.Equal("sk-direct", settings.ResolveApiKey());
    }
}
