using Cherub.Config;
using Cherub.Tui;

namespace Cherub.Cli;

/// <summary>Persists a `/model` change to config.cfg via <see cref="ConfigModelWriter"/>.</summary>
public sealed class ConfigModelStore : IModelStore
{
    private readonly ConfigPaths _paths;

    public ConfigModelStore(ConfigPaths paths)
    {
        _paths = paths;
    }

    public void Save(string model) => ConfigModelWriter.SetModel(_paths, model);
}
