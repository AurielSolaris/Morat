using Cherub.Config;
using Cherub.Tui;

namespace Cherub.Cli;

/// <summary>
/// The first-run interview. Cherub does not pick up ambient credentials on its own, so the
/// very first use asks the user how they want to run — provider, model, and how to
/// authenticate — and writes the answers to config.cfg. No secret is ever entered or stored:
/// the user gives the <em>name</em> of the environment variable that holds their key.
/// </summary>
public static class FirstRunSetup
{
    public const string LocalProviders = "ollama, llamacpp";

    private static readonly Dictionary<string, string> KeyVarSuggestion = new(StringComparer.Ordinal)
    {
        ["anthropic"] = "ANTHROPIC_API_KEY",
        ["openai"] = "OPENAI_API_KEY",
        ["gemini"] = "GEMINI_API_KEY",
        ["mistral"] = "MISTRAL_API_KEY",
        ["openrouter"] = "OPENROUTER_API_KEY",
        ["custom"] = "CHERUB_API_KEY",
    };

    /// <summary>True if setup should run: there is no config.cfg yet.</summary>
    public static bool IsNeeded(ConfigPaths paths) => !File.Exists(paths.UserConfig);

    /// <summary>
    /// Runs the interview and writes config.cfg. Returns false without writing if the terminal
    /// can't prompt (piped input / CI) — the caller should then explain how to configure.
    /// </summary>
    public static bool Run(
        ConfigPaths paths,
        IAgentConsole console,
        Func<string, string?>? environment = null,
        Func<bool>? antLoginPresent = null)
    {
        var env = environment ?? Environment.GetEnvironmentVariable;
        var hasAntLogin = antLoginPresent ?? ProviderCatalog.AntLoginPresent;

        if (!console.IsInteractive)
        {
            console.Error("No config.cfg found, and this terminal can't prompt for setup.");
            console.Notice($"Create {paths.UserConfig}, or run `cherub {SetupCommand.Name}` in an interactive terminal.");
            return false;
        }

        console.Notice("Welcome to Morat. Let's set up how it runs — this writes config.cfg.");
        console.Notice("No API key is entered here; you'll give the name of the variable that holds it.\n");

        var provider = AskProvider(console);
        var config = new CherubConfig { Provider = provider };

        config = provider switch
        {
            "ollama" or "llamacpp" => config with
            {
                Model = AskRequired(console, $"Model id to run on {provider}:"),
                BaseUrl = AskLocalBaseUrl(console, provider),
            },
            "custom" => config with
            {
                BaseUrl = AskRequired(console, "Base URL of the OpenAI-compatible endpoint:"),
                Model = AskRequired(console, "Model id:"),
                ApiKeyEnv = AskKeyVariable(console, provider, env, optional: true),
            },
            "anthropic" => WithAnthropicAuth(console, env, hasAntLogin, config with { Model = AskAnthropicModel(console) }),
            _ => config with
            {
                Model = AskRequired(console, $"Model id to run on {provider}:"),
                ApiKeyEnv = AskKeyVariable(console, provider, env, optional: false),
            },
        };

        ConfigWriter.Write(paths, config);

        console.Notice($"\nWrote {paths.UserConfig}.");
        console.Notice($"Run `cherub {AuthCommand.Name}` to check your credential before the first prompt.");
        console.Notice($"Change any of this later by editing that file or re-running `cherub {SetupCommand.Name}`.\n");
        return true;
    }

    private static string AskProvider(IAgentConsole console)
    {
        var known = ProviderCatalog.Names;
        while (true)
        {
            var answer = Trim(console.Ask($"Which provider? [{ProviderCatalog.DefaultProvider}]\n({string.Join(", ", known)})"));
            if (string.IsNullOrEmpty(answer))
            {
                return ProviderCatalog.DefaultProvider;
            }

            var normalized = answer.ToLowerInvariant();
            if (known.Contains(normalized))
            {
                return normalized;
            }

            console.Error($"'{answer}' is not one of: {string.Join(", ", known)}.");
        }
    }

    private static CherubConfig WithAnthropicAuth(
        IAgentConsole console,
        Func<string, string?> env,
        Func<bool> hasAntLogin,
        CherubConfig config)
    {
        var choice = Trim(console.Ask(
            "How will you sign in to Anthropic?\n"
            + "  [1] API key in an environment variable (recommended)\n"
            + "  [2] Use my Claude Code or `ant` CLI login (advanced)\n[1]"));

        if (choice == "2")
        {
            // Tell them now if there's nothing to use, rather than at the first request.
            if (!hasAntLogin())
            {
                console.Error("No Claude Code / `ant` CLI login or credential was found on this machine yet.");
                console.Notice("Sign in with one of those first (then check with `cherub auth`), or re-run setup and pick [1] to use an API key.");
            }
            else
            {
                console.Notice("Morat will use whatever `ant auth login` set up. Check it with `cherub auth`.");
            }

            return config with { AnthropicAuth = "cli" };
        }

        return config with
        {
            AnthropicAuth = "explicit",
            ApiKeyEnv = AskKeyVariable(console, "anthropic", env, optional: false),
        };
    }

    private static string? AskAnthropicModel(IAgentConsole console)
    {
        var answer = Trim(console.Ask($"Model id? [{AnthropicDefaultModelHint}] (blank for the default)"));
        return string.IsNullOrEmpty(answer) ? null : answer;
    }

    private static string AskKeyVariable(IAgentConsole console, string provider, Func<string, string?> env, bool optional)
    {
        var suggestion = KeyVarSuggestion.GetValueOrDefault(provider, "CHERUB_API_KEY");
        var prompt = optional
            ? $"Name of the environment variable holding the API key (blank for none): [{suggestion}]"
            : $"Name of the environment variable holding the API key: [{suggestion}]";

        var name = Trim(console.Ask(prompt));
        if (string.IsNullOrEmpty(name))
        {
            name = suggestion;
        }

        // Warn now rather than fail on the first turn: the variable is often not set yet.
        if (string.IsNullOrWhiteSpace(env(name)))
        {
            console.Notice($"Note: {name} isn't set in this environment yet. Set it before running: it is read at run time, never stored.");
        }

        return name;
    }

    private static string AskLocalBaseUrl(IAgentConsole console, string provider)
    {
        var suggestion = provider == "ollama" ? "http://localhost:11434/v1" : "http://localhost:8080/v1";
        var answer = Trim(console.Ask($"Base URL: [{suggestion}]"));
        return string.IsNullOrEmpty(answer) ? suggestion : answer;
    }

    private static string AskRequired(IAgentConsole console, string question)
    {
        while (true)
        {
            var answer = Trim(console.Ask(question));
            if (!string.IsNullOrEmpty(answer))
            {
                return answer;
            }

            console.Error("A value is required.");
        }
    }

    private static string Trim(string? value) => value?.Trim() ?? string.Empty;

    private const string AnthropicDefaultModelHint = "claude-opus-4-8";
}
