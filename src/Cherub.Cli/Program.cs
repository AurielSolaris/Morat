using Cherub.Cli;
using Cherub.Config;
using Cherub.Core.Agents;
using Cherub.Tools.Http;
using Cherub.Tui;
using Cherub.Vfs;

var console = new SpectreAgentConsole();
var paths = ConfigPaths.ForCurrentDirectory();
var command = args.Length > 0 ? args[0].ToLowerInvariant() : null;

if (command == RepairEnvCommand.Name)
{
    return RepairEnvCommand.Run(paths, console);
}

if (command == SetupCommand.Name)
{
    return SetupCommand.Run(paths, console);
}

// First use: ask how to run before doing anything. Cherub never picks up ambient
// credentials on its own, so the initial setup is a deliberate, user-driven step.
if (FirstRunSetup.IsNeeded(paths) && !FirstRunSetup.Run(paths, console))
{
    return 1;
}

try
{
    var env = EnvRepair.LoadOrRepair(paths, out var health);
    if (health != EnvHealth.Healthy)
    {
        console.Notice($"{ConfigPaths.EnvConfigFileName} was {health.ToString().ToLowerInvariant()}; regenerated it");
    }

    var settings = new SettingsResolver(env);

    if (command == AuthCommand.Name)
    {
        return AuthCommand.Run(settings, console);
    }

    var provider = ProviderCatalog.Selected(settings);

    using var fetcher = new HttpFetcher(RuntimeConfiguration.Http(settings));

    // The agent works the current directory through a virtual mount, so it only ever sees
    // '/work/...' — the real host path stays on this side of the VFS.
    var mounts = new VfsMountTable(VfsMount.ForCurrentOs("work", Directory.GetCurrentDirectory()));

    var (tools, journal, draft) = Kelim.Assemble(
        settings,
        fetcher,
        new ConsoleShomer(console, RuntimeConfiguration.ConsentTimeout(settings)),
        RuntimeConfiguration.Policy(settings),
        mounts);

    var agent = new Agent(
        ProviderCatalog.Create(provider, settings),
        tools,
        RuntimeConfiguration.Agent(provider, settings));

    await new AgentShell(
        agent,
        console,
        provider,
        new ConfigModelStore(paths),
        new FileConversationStore(paths),
        new ZikaronChangeLedger(journal),
        draft is null ? null : new DemutWorkspaceDraft(draft)).RunAsync();
    return 0;
}
catch (Exception ex)
{
    console.Error($"morat: {ex.Message}");
    console.Notice(
        $"Re-run `morat {SetupCommand.Name}` to reconfigure, `morat {AuthCommand.Name}` to check "
        + $"credentials, or `morat {RepairEnvCommand.Name}` if the generated config looks wrong.");
    return 1;
}
