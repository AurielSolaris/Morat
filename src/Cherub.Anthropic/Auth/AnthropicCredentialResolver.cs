namespace Cherub.Anthropic.Auth;

/// <summary>
/// Reports which credential the Anthropic SDK will use.
/// </summary>
/// <remarks>
/// This does not perform authentication. The SDK auto-resolves credentials itself when no
/// explicit key is supplied, so this mirrors its documented precedence in order to explain
/// the choice and flag the configurations that fail confusingly. Because it is a mirror and
/// not the mechanism, its output is advisory: never gate client construction on it, or a
/// divergence between the two would turn a working setup into a refusal.
/// </remarks>
public static class AnthropicCredentialResolver
{
    public static AnthropicAuthDiagnosis Diagnose(IAnthropicEnvironment? environment = null)
    {
        var env = environment ?? SystemAnthropicEnvironment.Instance;
        var warnings = new List<string>();

        var apiKey = env.GetVariable(AnthropicEnvironmentNames.ApiKey);
        var authToken = env.GetVariable(AnthropicEnvironmentNames.AuthToken);

        if (apiKey is not null && authToken is not null)
        {
            warnings.Add(
                $"{AnthropicEnvironmentNames.ApiKey} and {AnthropicEnvironmentNames.AuthToken} are both set. "
                + "The SDK sends both headers and the API rejects the request. Unset one.");
        }

        AddFederationWarnings(env, warnings);

        if (apiKey is not null)
        {
            if (apiKey.Length == 0)
            {
                warnings.Add(
                    $"{AnthropicEnvironmentNames.ApiKey} is set but empty. It still outranks every other "
                    + "method and will authenticate with an empty key. Unset it to fall through to a profile.");
            }

            return Result(AnthropicAuthMethod.ApiKey, AnthropicEnvironmentNames.ApiKey, warnings);
        }

        if (authToken is not null)
        {
            return Result(AnthropicAuthMethod.AuthToken, AnthropicEnvironmentNames.AuthToken, warnings);
        }

        var profile = env.GetVariable(AnthropicEnvironmentNames.Profile);
        if (!string.IsNullOrWhiteSpace(profile))
        {
            // A named profile that does not exist is an error, not a fall-through, so say so
            // rather than letting the user think federation or the default profile took over.
            if (!env.FileExists(CredentialsPath(env, profile)))
            {
                warnings.Add(
                    $"{AnthropicEnvironmentNames.Profile} names '{profile}', but no stored credential was "
                    + $"found at {CredentialsPath(env, profile)}. Run `ant auth login --profile {profile}`.");
            }

            return Result(AnthropicAuthMethod.NamedProfile, profile, warnings);
        }

        if (HasFederation(env))
        {
            return Result(
                AnthropicAuthMethod.WorkloadIdentityFederation,
                env.GetVariable(AnthropicEnvironmentNames.FederationRuleId) ?? "federation",
                warnings);
        }

        var defaultCredentials = CredentialsPath(env, AnthropicEnvironmentNames.DefaultProfileName);
        if (env.FileExists(defaultCredentials))
        {
            return Result(AnthropicAuthMethod.DefaultProfile, defaultCredentials, warnings);
        }

        return Result(AnthropicAuthMethod.None, string.Empty, warnings);
    }

    public static string CredentialsPath(IAnthropicEnvironment environment, string profile) =>
        Path.Combine(environment.ConfigDirectory, "credentials", $"{profile}.json");

    private static bool HasFederation(IAnthropicEnvironment env)
    {
        foreach (var name in AnthropicEnvironmentNames.FederationRequired)
        {
            if (string.IsNullOrWhiteSpace(env.GetVariable(name)))
            {
                // The token may be supplied inline instead of by file.
                if (name == AnthropicEnvironmentNames.IdentityTokenFile &&
                    !string.IsNullOrWhiteSpace(env.GetVariable(AnthropicEnvironmentNames.IdentityToken)))
                {
                    continue;
                }

                return false;
            }
        }

        return true;
    }

    private static void AddFederationWarnings(IAnthropicEnvironment env, List<string> warnings)
    {
        var present = AnthropicEnvironmentNames.FederationRequired
            .Where(name => !string.IsNullOrWhiteSpace(env.GetVariable(name)))
            .ToList();

        if (!string.IsNullOrWhiteSpace(env.GetVariable(AnthropicEnvironmentNames.IdentityToken)) &&
            !present.Contains(AnthropicEnvironmentNames.IdentityTokenFile))
        {
            present.Add(AnthropicEnvironmentNames.IdentityTokenFile);
        }

        if (present.Count > 0 && present.Count < AnthropicEnvironmentNames.FederationRequired.Count)
        {
            var missing = AnthropicEnvironmentNames.FederationRequired.Except(present);
            warnings.Add(
                "Workload identity federation is partly configured and will not activate. Missing: "
                + string.Join(", ", missing) + ".");
        }
    }

    private static AnthropicAuthDiagnosis Result(
        AnthropicAuthMethod method,
        string source,
        List<string> warnings) => new(method, source, warnings);
}
