using Cherub.Config;
using Cherub.Tui;

namespace Cherub.Cli;

/// <summary>`cherub setup` — (re-)run the first-run interview on demand.</summary>
public static class SetupCommand
{
    public const string Name = "setup";

    public static int Run(ConfigPaths paths, IAgentConsole console)
    {
        if (File.Exists(paths.UserConfig))
        {
            console.Notice($"{paths.UserConfig} already exists; setup will overwrite it.");
        }

        if (!FirstRunSetup.Run(paths, console))
        {
            return 1;
        }

        // Rebuild the generated file so the next run reflects the new answers immediately.
        EnvRepair.Repair(paths);
        return 0;
    }
}
