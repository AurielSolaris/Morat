namespace Cherub.Anthropic.Auth;

/// <summary>How Cherub is allowed to obtain an Anthropic credential.</summary>
public enum AnthropicAuthMode
{
    /// <summary>
    /// The default. Use only a key Cherub was explicitly given (an environment variable the
    /// user set or pointed at). Never fall through to an `ant` OAuth profile, workload
    /// identity federation, or any other ambient credential — using someone's personal login
    /// without them asking is a privacy violation and can spend against their account.
    /// </summary>
    Explicit,

    /// <summary>
    /// Opt-in. Allow the SDK's full auto-resolution: an OAuth profile from an Anthropic CLI
    /// login (Claude Code or `ant auth login`), workload identity federation, or an ambient
    /// auth token. Only for users who have deliberately chosen to let Cherub use their CLI
    /// login. Whether a given CLI writes to the store the SDK reads is verified at run time —
    /// `cherub auth` reports what is actually found.
    /// </summary>
    Cli,
}
