using Cherub.Anthropic.Auth;
using Cherub.Config;
using Cherub.Tui;

namespace Cherub.Cli;

/// <summary>`cherub auth` — reports which credential will be used, and why.</summary>
public static class AuthCommand
{
    public const string Name = "auth";

    public static int Run(SettingsResolver settings, IAgentConsole console)
    {
        var provider = ProviderCatalog.Selected(settings);
        console.Notice($"provider: {provider}");

        return provider == ProviderCatalog.DefaultProvider
            ? ReportAnthropic(settings, console)
            : ReportBearerProvider(provider, settings, console);
    }

    private static int ReportAnthropic(SettingsResolver settings, IAgentConsole console)
    {
        if (ProviderCatalog.AnthropicMode(settings) == AnthropicAuthMode.Cli)
        {
            return ReportAnthropicCli(console);
        }

        // Default: explicit key only. Report the variable the key came from, never the key.
        var source = settings.ResolveApiKeySource(ProviderCatalog.AnthropicKeyVariable);
        if (source is null)
        {
            console.Error("No Anthropic API key configured.");
            console.Notice($"Set {ProviderCatalog.AnthropicKeyVariable} or CHERUB_API_KEY, or point \"apiKeyEnv\" at the variable holding it.");
            console.Notice("Your `ant` CLI login is not used unless you set \"anthropicAuth\": \"cli\".");
            return 1;
        }

        console.Notice($"auth:     API key from {source} (explicit mode)");
        return 0;
    }

    private static int ReportAnthropicCli(IAgentConsole console)
    {
        console.Notice("auth:     cli mode — uses your Claude Code / `ant` CLI login, federation, or ambient credentials");

        var diagnosis = AnthropicCredentialResolver.Diagnose();
        console.Notice($"          {diagnosis.Describe()}");

        foreach (var warning in diagnosis.Warnings)
        {
            console.Error(warning);
        }

        if (!diagnosis.HasCredential)
        {
            console.Error("No credential found.");
            console.Notice("Sign in with Claude Code or `ant auth login`, or switch to an API key by setting \"anthropicAuth\": \"explicit\".");
            return 1;
        }

        // Non-zero on a warning: the request would fail in a way that doesn't look like an
        // auth problem, so scripts should be able to catch it here.
        return diagnosis.Warnings.Count == 0 ? 0 : 1;
    }

    private static int ReportBearerProvider(string provider, SettingsResolver settings, IAgentConsole console)
    {
        var named = settings.Get("CHERUB_API_KEY_ENV");
        var key = settings.ResolveApiKey();

        if (!string.IsNullOrEmpty(key))
        {
            console.Notice($"auth:     bearer token from {named ?? "the provider's own variable"}");
            return 0;
        }

        if (provider is "ollama" or "llamacpp")
        {
            console.Notice("auth:     none required for a local server");
            return 0;
        }

        console.Error($"No API key found for '{provider}'.");
        console.Notice(
            $"Export the provider's key variable, or set \"apiKeyEnv\" in {ConfigPaths.UserConfigFileName} "
            + "to the name of the variable holding it.");
        return 1;
    }
}
