namespace Cherub.Anthropic.Auth;

/// <summary>
/// Which credential the SDK will use, and anything about the setup that will surprise the
/// user. Advisory only — see <see cref="AnthropicCredentialResolver"/> for why.
/// </summary>
public sealed record AnthropicAuthDiagnosis(
    AnthropicAuthMethod Method,
    string Source,
    IReadOnlyList<string> Warnings)
{
    public bool HasCredential => Method != AnthropicAuthMethod.None;

    public string Describe() => Method switch
    {
        AnthropicAuthMethod.ApiKey => $"API key from {Source}",
        AnthropicAuthMethod.AuthToken => $"bearer token from {Source}",
        AnthropicAuthMethod.NamedProfile => $"OAuth profile '{Source}'",
        AnthropicAuthMethod.WorkloadIdentityFederation => $"workload identity federation ({Source})",
        AnthropicAuthMethod.DefaultProfile => $"default OAuth profile ({Source})",
        _ => "no credential found",
    };
}
