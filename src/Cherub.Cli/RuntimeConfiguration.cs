using Cherub.Config;
using Cherub.Core.Agents;
using Cherub.Core.Prompts;
using Cherub.Tools.Http;

namespace Cherub.Cli;

/// <summary>Turns resolved settings into the options each subsystem takes.</summary>
public static class RuntimeConfiguration
{
    public const string Persona =
        "You are Morat, a command-line research and engineering assistant. You have an "
        + "http_fetch tool; use it whenever a claim depends on live web content or an HTTP API, "
        + "rather than answering from memory. You also have fs_read, fs_write, and fs_list for "
        + "reaching files through the virtual filesystem. File and network access run through "
        + "Cherub, your guardian layer, which hides real host paths from you and refuses unsafe "
        + "requests — so work through the tools and virtual paths it gives you.";

    public static AgentOptions Agent(string provider, SettingsResolver settings)
    {
        var defaults = new AgentOptions();

        return defaults with
        {
            Model = ProviderCatalog.ResolveModel(provider, settings),
            // Grounding policy first, then the how-to for the file tools those grounded answers
            // depend on. Both are composed in; the fs guidance keeps the agent on virtual paths.
            SystemPrompt = VirtualFilesystemPrompt.Append(GroundedAnswerPrompt.For(Persona)),
            MaxTokens = settings.GetInt("CHERUB_MAX_TOKENS", defaults.MaxTokens),
            MaxIterations = settings.GetInt("CHERUB_MAX_ITERATIONS", defaults.MaxIterations),
            Thinking = settings.GetBool("CHERUB_THINKING", defaults.Thinking),
            Effort = ParseEffort(settings.Get("CHERUB_EFFORT"), defaults.Effort),
        };
    }

    public static HttpFetchOptions Http(SettingsResolver settings)
    {
        var defaults = new HttpFetchOptions();

        return defaults with
        {
            MaxResponseBytes = settings.GetInt("CHERUB_HTTP_MAX_RESPONSE_BYTES", defaults.MaxResponseBytes),
            Timeout = TimeSpan.FromSeconds(
                settings.GetInt("CHERUB_HTTP_TIMEOUT_SECONDS", (int)defaults.Timeout.TotalSeconds)),
            AllowPrivateNetwork = settings.GetBool(
                "CHERUB_HTTP_ALLOW_PRIVATE_NETWORK",
                defaults.AllowPrivateNetwork),
            AllowedHosts = settings.GetList("CHERUB_HTTP_ALLOWED_HOSTS"),
        };
    }

    public static ReasoningEffort ParseEffort(string? value, ReasoningEffort fallback) =>
        Enum.TryParse<ReasoningEffort>(value, ignoreCase: true, out var effort) ? effort : fallback;
}
