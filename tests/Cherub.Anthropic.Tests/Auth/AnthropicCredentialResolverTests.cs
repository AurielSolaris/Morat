using Cherub.Anthropic.Auth;

namespace Cherub.Anthropic.Tests.Auth;

public class AnthropicCredentialResolverTests
{
    private static AnthropicAuthDiagnosis Diagnose(FakeAnthropicEnvironment env) =>
        AnthropicCredentialResolver.Diagnose(env);

    [Fact]
    public void An_api_key_is_the_first_choice()
    {
        var result = Diagnose(new FakeAnthropicEnvironment().With(AnthropicEnvironmentNames.ApiKey, "sk-ant-x"));

        Assert.Equal(AnthropicAuthMethod.ApiKey, result.Method);
        Assert.True(result.HasCredential);
        Assert.Empty(result.Warnings);
    }

    [Fact]
    public void An_auth_token_is_used_when_no_api_key_is_set()
    {
        var result = Diagnose(new FakeAnthropicEnvironment().With(AnthropicEnvironmentNames.AuthToken, "bearer"));

        Assert.Equal(AnthropicAuthMethod.AuthToken, result.Method);
    }

    [Fact]
    public void An_api_key_outranks_every_other_method()
    {
        var env = new FakeAnthropicEnvironment()
            .With(AnthropicEnvironmentNames.ApiKey, "sk-ant-x")
            .With(AnthropicEnvironmentNames.Profile, "work")
            .WithProfile("work")
            .WithFederation();

        Assert.Equal(AnthropicAuthMethod.ApiKey, Diagnose(env).Method);
    }

    [Fact]
    public void Setting_both_key_and_token_is_flagged_because_the_api_rejects_it()
    {
        var env = new FakeAnthropicEnvironment()
            .With(AnthropicEnvironmentNames.ApiKey, "sk-ant-x")
            .With(AnthropicEnvironmentNames.AuthToken, "bearer");

        var result = Diagnose(env);

        Assert.Equal(AnthropicAuthMethod.ApiKey, result.Method);
        Assert.Contains(result.Warnings, w => w.Contains("rejects"));
    }

    [Fact]
    public void An_empty_api_key_still_wins_and_is_called_out()
    {
        var env = new FakeAnthropicEnvironment()
            .With(AnthropicEnvironmentNames.ApiKey, string.Empty)
            .WithProfile(AnthropicEnvironmentNames.DefaultProfileName);

        var result = Diagnose(env);

        Assert.Equal(AnthropicAuthMethod.ApiKey, result.Method);
        Assert.Contains(result.Warnings, w => w.Contains("set but empty"));
    }

    [Fact]
    public void A_named_profile_is_used_when_no_variable_credential_exists()
    {
        var env = new FakeAnthropicEnvironment()
            .With(AnthropicEnvironmentNames.Profile, "work")
            .WithProfile("work");

        var result = Diagnose(env);

        Assert.Equal(AnthropicAuthMethod.NamedProfile, result.Method);
        Assert.Equal("work", result.Source);
        Assert.Empty(result.Warnings);
    }

    [Fact]
    public void A_named_profile_outranks_federation()
    {
        var env = new FakeAnthropicEnvironment()
            .With(AnthropicEnvironmentNames.Profile, "work")
            .WithProfile("work")
            .WithFederation();

        Assert.Equal(AnthropicAuthMethod.NamedProfile, Diagnose(env).Method);
    }

    [Fact]
    public void A_named_profile_that_does_not_exist_is_reported_rather_than_falling_through()
    {
        var env = new FakeAnthropicEnvironment()
            .With(AnthropicEnvironmentNames.Profile, "missing")
            .WithProfile(AnthropicEnvironmentNames.DefaultProfileName);

        var result = Diagnose(env);

        Assert.Equal(AnthropicAuthMethod.NamedProfile, result.Method);
        Assert.Contains(result.Warnings, w => w.Contains("ant auth login --profile missing"));
    }

    [Fact]
    public void Federation_activates_when_every_variable_is_present()
    {
        var result = Diagnose(new FakeAnthropicEnvironment().WithFederation());

        Assert.Equal(AnthropicAuthMethod.WorkloadIdentityFederation, result.Method);
        Assert.Empty(result.Warnings);
    }

    [Fact]
    public void Federation_accepts_an_inline_identity_token_instead_of_a_file()
    {
        var env = new FakeAnthropicEnvironment()
            .With(AnthropicEnvironmentNames.FederationRuleId, "rule")
            .With(AnthropicEnvironmentNames.OrganizationId, "org")
            .With(AnthropicEnvironmentNames.ServiceAccountId, "svc")
            .With(AnthropicEnvironmentNames.IdentityToken, "jwt");

        var result = Diagnose(env);

        Assert.Equal(AnthropicAuthMethod.WorkloadIdentityFederation, result.Method);
        Assert.Empty(result.Warnings);
    }

    [Fact]
    public void Partial_federation_does_not_activate_and_names_what_is_missing()
    {
        var env = new FakeAnthropicEnvironment()
            .With(AnthropicEnvironmentNames.FederationRuleId, "rule")
            .With(AnthropicEnvironmentNames.OrganizationId, "org");

        var result = Diagnose(env);

        Assert.NotEqual(AnthropicAuthMethod.WorkloadIdentityFederation, result.Method);
        Assert.Contains(result.Warnings, w => w.Contains(AnthropicEnvironmentNames.ServiceAccountId));
    }

    [Fact]
    public void The_default_profile_is_the_last_resort()
    {
        var env = new FakeAnthropicEnvironment().WithProfile(AnthropicEnvironmentNames.DefaultProfileName);

        var result = Diagnose(env);

        Assert.Equal(AnthropicAuthMethod.DefaultProfile, result.Method);
    }

    [Fact]
    public void An_empty_environment_reports_no_credential()
    {
        var result = Diagnose(new FakeAnthropicEnvironment());

        Assert.Equal(AnthropicAuthMethod.None, result.Method);
        Assert.False(result.HasCredential);
        Assert.Equal("no credential found", result.Describe());
    }

    [Fact]
    public void Precedence_is_ordered_by_the_enum_value()
    {
        Assert.True(AnthropicAuthMethod.ApiKey < AnthropicAuthMethod.AuthToken);
        Assert.True(AnthropicAuthMethod.AuthToken < AnthropicAuthMethod.NamedProfile);
        Assert.True(AnthropicAuthMethod.NamedProfile < AnthropicAuthMethod.WorkloadIdentityFederation);
        Assert.True(AnthropicAuthMethod.WorkloadIdentityFederation < AnthropicAuthMethod.DefaultProfile);
    }

    [Theory]
    [InlineData(AnthropicAuthMethod.ApiKey, "API key")]
    [InlineData(AnthropicAuthMethod.AuthToken, "bearer token")]
    [InlineData(AnthropicAuthMethod.NamedProfile, "OAuth profile")]
    [InlineData(AnthropicAuthMethod.WorkloadIdentityFederation, "workload identity federation")]
    [InlineData(AnthropicAuthMethod.DefaultProfile, "default OAuth profile")]
    public void Every_method_describes_itself(AnthropicAuthMethod method, string expected)
    {
        var diagnosis = new AnthropicAuthDiagnosis(method, "src", []);

        Assert.Contains(expected, diagnosis.Describe());
    }
}
