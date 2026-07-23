using Cherub.Anthropic.Auth;

namespace Cherub.Anthropic.Tests.Auth;

/// <summary>An in-memory environment so precedence can be tested without real credentials.</summary>
internal sealed class FakeAnthropicEnvironment : IAnthropicEnvironment
{
    private readonly Dictionary<string, string> _variables = new(StringComparer.Ordinal);
    private readonly HashSet<string> _files = new(StringComparer.OrdinalIgnoreCase);

    public string ConfigDirectory { get; set; } = Path.Combine("home", "anthropic");

    public string? GetVariable(string name) => _variables.GetValueOrDefault(name);

    public bool FileExists(string path) => _files.Contains(path);

    /// <summary>Sets a variable. An empty string means "set but empty", which is not the same as unset.</summary>
    public FakeAnthropicEnvironment With(string name, string value)
    {
        _variables[name] = value;
        return this;
    }

    public FakeAnthropicEnvironment WithProfile(string name)
    {
        _files.Add(AnthropicCredentialResolver.CredentialsPath(this, name));
        return this;
    }

    public FakeAnthropicEnvironment WithFederation()
    {
        foreach (var name in AnthropicEnvironmentNames.FederationRequired)
        {
            With(name, $"value-for-{name}");
        }

        return this;
    }
}
