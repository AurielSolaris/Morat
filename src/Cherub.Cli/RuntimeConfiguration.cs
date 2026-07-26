using Cherub.Config;
using Cherub.Core.Agents;
using Cherub.Core.Prompts;
using Cherub.Shomer;
using Cherub.Tools.Http;
using Cherub.Tools.Maaseh;
using Cherub.Tui;

namespace Cherub.Cli;

/// <summary>Turns resolved settings into the options each subsystem takes.</summary>
public static class RuntimeConfiguration
{
    public const string Persona =
        "You are Morat, a command-line research and engineering assistant. You have an "
        + "http_fetch tool; use it whenever a claim depends on live web content or an HTTP API, "
        + "rather than answering from memory. You also have fs_list, fs_glob, fs_grep, fs_read, "
        + "fs_edit, and fs_write for reaching files through the virtual filesystem. File and "
        + "network access run through Cherub, your guardian layer, which hides real host paths "
        + "from you, keeps your changes in a working copy until the user accepts them, and "
        + "refuses unsafe requests — so work through the tools and virtual paths it gives you.";

    public static AgentOptions Agent(string provider, SettingsResolver settings)
    {
        var defaults = new AgentOptions();

        return defaults with
        {
            Model = ProviderCatalog.ResolveModel(provider, settings),
            // Grounding policy first, then the how-to for the file tools those grounded answers
            // depend on, then the duty of care that assumes both — addressing before discipline,
            // or the second is advice about tools the model has not been taught to call.
            SystemPrompt = MishmeretPrompt.Append(
                VirtualFilesystemPrompt.Append(GroundedAnswerPrompt.For(Persona))),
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

    /// <summary>
    /// Whether the agent writes into a working copy the operator reviews. On unless turned off:
    /// it is the safer default, and reviewing a change set as a diff beats approving writes one
    /// at a time.
    /// </summary>
    public static bool Staged(SettingsResolver settings) => settings.GetBool("CHERUB_STAGED", true);

    /// <summary>The watchman's standing grants: whatever the operator wrote into config.cfg.</summary>
    public static ShomerPolicy Policy(SettingsResolver settings) =>
        new(settings.GetList("CHERUB_ALWAYS_ALLOW"));

    public static TimeSpan ConsentTimeout(SettingsResolver settings) =>
        TimeSpan.FromSeconds(settings.GetInt(
            "CHERUB_CONSENT_TIMEOUT_SECONDS", (int)ConsoleShomer.DefaultPatience.TotalSeconds));

    /// <summary>
    /// False unless the operator asked for it. The watchman makes execution safe to use, but
    /// whether an agent may run commands on this machine at all is not a default to assume.
    /// </summary>
    public static bool ShellEnabled(SettingsResolver settings) =>
        settings.GetBool("CHERUB_SHELL", false);

    public static MaasehOptions Shell(SettingsResolver settings)
    {
        var defaults = new MaasehOptions();

        return defaults with
        {
            Timeout = TimeSpan.FromSeconds(settings.GetInt(
                "CHERUB_SHELL_TIMEOUT_SECONDS", (int)defaults.Timeout.TotalSeconds)),
        };
    }

    public static ReasoningEffort ParseEffort(string? value, ReasoningEffort fallback) =>
        Enum.TryParse<ReasoningEffort>(value, ignoreCase: true, out var effort) ? effort : fallback;
}
