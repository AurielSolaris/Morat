namespace Cherub.Config;

/// <summary>
/// Rebuilds .cherub/env.cfg from config.cfg. env.cfg is disposable by design: it holds no
/// information that config.cfg does not, so repair is always safe to run.
/// </summary>
public static class EnvRepair
{
    public static EnvHealth Check(ConfigPaths paths)
    {
        if (!File.Exists(paths.EnvConfig))
        {
            return EnvHealth.Missing;
        }

        if (!EnvConfig.TryParse(File.ReadAllText(paths.EnvConfig), out var env, out _))
        {
            return EnvHealth.Corrupt;
        }

        var sourceHash = EnvConfigBuilder.Hash(ReadSource(paths));
        return env.SourceHash == sourceHash ? EnvHealth.Healthy : EnvHealth.Stale;
    }

    /// <summary>Regenerates env.cfg unconditionally and returns what was written.</summary>
    public static EnvConfig Repair(ConfigPaths paths)
    {
        var sourceText = ReadSource(paths);
        var env = EnvConfigBuilder.Build(ConfigLoader.Load(sourceText), sourceText);

        Directory.CreateDirectory(paths.StateDirectory);

        // Written via a temp file so an interrupted write cannot leave a half-file behind -
        // the corruption case this command exists to fix.
        var temporary = paths.EnvConfig + ".tmp";
        File.WriteAllText(temporary, env.Serialize());
        File.Move(temporary, paths.EnvConfig, overwrite: true);

        return env;
    }

    /// <summary>Reads env.cfg, regenerating it first when it is missing, corrupt, or stale.</summary>
    public static EnvConfig LoadOrRepair(ConfigPaths paths, out EnvHealth healthBefore)
    {
        healthBefore = Check(paths);

        return healthBefore == EnvHealth.Healthy && EnvConfig.TryParse(
            File.ReadAllText(paths.EnvConfig),
            out var env,
            out _)
            ? env
            : Repair(paths);
    }

    private static string ReadSource(ConfigPaths paths) =>
        File.Exists(paths.UserConfig) ? File.ReadAllText(paths.UserConfig) : string.Empty;
}
