using Cherub.Anthropic.Auth;

namespace Cherub.Anthropic.Tests.Auth;

public class AnthropicClientFactoryTests
{
    [Fact]
    public void Explicit_mode_with_no_credential_refuses_to_build_a_keyless_client()
    {
        var settings = new AnthropicClientSettings { Mode = AnthropicAuthMode.Explicit };

        var ex = Assert.Throws<InvalidOperationException>(() => AnthropicClientFactory.Create(settings));

        Assert.Contains("ambient auto-resolution is disabled", ex.Message);
    }

    [Fact]
    public void Explicit_mode_treats_a_blank_key_as_no_credential()
    {
        var settings = new AnthropicClientSettings { ApiKey = "   ", Mode = AnthropicAuthMode.Explicit };

        Assert.Throws<InvalidOperationException>(() => AnthropicClientFactory.Create(settings));
    }

    [Fact]
    public void Explicit_mode_with_a_key_builds_a_client()
    {
        var settings = new AnthropicClientSettings { ApiKey = "sk-ant-value" };

        var client = AnthropicClientFactory.Create(settings);

        Assert.NotNull(client);
    }

    [Fact]
    public void An_auth_token_is_accepted_as_an_explicit_credential()
    {
        var settings = new AnthropicClientSettings { AuthToken = "bearer-token" };

        var client = AnthropicClientFactory.Create(settings);

        Assert.NotNull(client);
    }

    [Fact]
    public void Cli_mode_allows_a_keyless_client_for_sdk_auto_resolution()
    {
        var settings = new AnthropicClientSettings { Mode = AnthropicAuthMode.Cli };

        var client = AnthropicClientFactory.Create(settings);

        Assert.NotNull(client);
    }

    [Fact]
    public void A_base_url_is_applied()
    {
        var settings = new AnthropicClientSettings { ApiKey = "sk-ant", BaseUrl = "https://proxy.example/v1" };

        var client = AnthropicClientFactory.Create(settings);

        Assert.Equal("https://proxy.example/v1", client.BaseUrl);
    }

    [Fact]
    public void The_default_mode_is_explicit()
    {
        Assert.Equal(AnthropicAuthMode.Explicit, new AnthropicClientSettings().Mode);
    }
}
