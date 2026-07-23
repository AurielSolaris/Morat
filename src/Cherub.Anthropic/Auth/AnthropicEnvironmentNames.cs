namespace Cherub.Anthropic.Auth;

/// <summary>The environment variables the Anthropic SDK and CLI read.</summary>
public static class AnthropicEnvironmentNames
{
    public const string ApiKey = "ANTHROPIC_API_KEY";
    public const string AuthToken = "ANTHROPIC_AUTH_TOKEN";
    public const string Profile = "ANTHROPIC_PROFILE";
    public const string ConfigDir = "ANTHROPIC_CONFIG_DIR";
    public const string BaseUrl = "ANTHROPIC_BASE_URL";

    public const string FederationRuleId = "ANTHROPIC_FEDERATION_RULE_ID";
    public const string OrganizationId = "ANTHROPIC_ORGANIZATION_ID";
    public const string ServiceAccountId = "ANTHROPIC_SERVICE_ACCOUNT_ID";
    public const string IdentityTokenFile = "ANTHROPIC_IDENTITY_TOKEN_FILE";
    public const string IdentityToken = "ANTHROPIC_IDENTITY_TOKEN";
    public const string WorkspaceId = "ANTHROPIC_WORKSPACE_ID";

    /// <summary>The four that must all be present for federation to activate.</summary>
    public static IReadOnlyList<string> FederationRequired =>
        [FederationRuleId, OrganizationId, ServiceAccountId, IdentityTokenFile];

    public const string DefaultProfileName = "default";
}
