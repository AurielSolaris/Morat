using Cherub.Config;
using Cherub.Tui;

namespace Cherub.Cli;

/// <summary>`cherub repair-env` — rebuilds .cherub/env.cfg from config.cfg.</summary>
public static class RepairEnvCommand
{
    public const string Name = "repair-env";

    public static int Run(ConfigPaths paths, IAgentConsole console)
    {
        var before = EnvRepair.Check(paths);

        try
        {
            var env = EnvRepair.Repair(paths);
            console.Notice($"was: {Describe(before)}");
            console.Notice($"rebuilt {paths.EnvConfig} with {env.Values.Count} setting(s) from {paths.UserConfig}");
            return 0;
        }
        catch (Exception ex)
        {
            console.Error($"could not rebuild env.cfg: {ex.Message}");
            console.Notice($"fix {paths.UserConfig} and run `cherub {Name}` again");
            return 1;
        }
    }

    private static string Describe(EnvHealth health) => health switch
    {
        EnvHealth.Missing => "missing",
        EnvHealth.Corrupt => "corrupt",
        EnvHealth.Stale => "stale (config.cfg changed since it was generated)",
        _ => "healthy",
    };
}
