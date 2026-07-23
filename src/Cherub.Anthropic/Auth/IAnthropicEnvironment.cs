namespace Cherub.Anthropic.Auth;

/// <summary>
/// The ambient state credential resolution depends on. Abstracted so the precedence rules
/// can be tested without touching real environment variables or a real home directory.
/// </summary>
public interface IAnthropicEnvironment
{
    /// <summary>
    /// The raw variable value: null when unset, empty string when set but empty. The
    /// difference matters — an empty ANTHROPIC_API_KEY still outranks every other method.
    /// </summary>
    string? GetVariable(string name);

    bool FileExists(string path);

    /// <summary>Root of the CLI's config directory, honouring ANTHROPIC_CONFIG_DIR.</summary>
    string ConfigDirectory { get; }
}
