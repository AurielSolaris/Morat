namespace Cherub.Anthropic.Auth;

/// <summary>
/// The credential sources the Anthropic SDK resolves, in the order it tries them.
/// The numbering is the precedence: a lower value wins.
/// </summary>
public enum AnthropicAuthMethod
{
    /// <summary>ANTHROPIC_API_KEY.</summary>
    ApiKey = 0,

    /// <summary>ANTHROPIC_AUTH_TOKEN — a bearer token rather than a key.</summary>
    AuthToken = 1,

    /// <summary>An OAuth profile from `ant auth login`, named by ANTHROPIC_PROFILE.</summary>
    NamedProfile = 2,

    /// <summary>Workload identity federation: an OIDC JWT exchanged for a short-lived token.</summary>
    WorkloadIdentityFederation = 3,

    /// <summary>The default OAuth profile on disk.</summary>
    DefaultProfile = 4,

    /// <summary>Nothing found. Requests will fail until a credential is configured.</summary>
    None = 99,
}
