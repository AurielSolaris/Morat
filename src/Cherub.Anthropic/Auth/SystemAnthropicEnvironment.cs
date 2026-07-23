namespace Cherub.Anthropic.Auth;

/// <summary>Reads the real process environment and file system.</summary>
public sealed class SystemAnthropicEnvironment : IAnthropicEnvironment
{
    public static SystemAnthropicEnvironment Instance { get; } = new();

    public string? GetVariable(string name) => Environment.GetEnvironmentVariable(name);

    public bool FileExists(string path) => File.Exists(path);

    public string ConfigDirectory
    {
        get
        {
            var configured = GetVariable(AnthropicEnvironmentNames.ConfigDir);
            if (!string.IsNullOrWhiteSpace(configured))
            {
                return configured;
            }

            // The CLI stores profiles under %APPDATA%\Anthropic on Windows and
            // $XDG_CONFIG_HOME (or ~/.config) elsewhere.
            if (OperatingSystem.IsWindows())
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Anthropic");
            }

            var xdg = GetVariable("XDG_CONFIG_HOME");
            var home = string.IsNullOrWhiteSpace(xdg)
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config")
                : xdg;

            return Path.Combine(home, "anthropic");
        }
    }
}
