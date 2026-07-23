namespace Cherub.Tui;

/// <summary>
/// Persists a `/model` change so it survives restarts. Kept as a seam so the shell doesn't
/// depend on the config layer; a null store means the change stays in-memory only.
/// </summary>
public interface IModelStore
{
    /// <summary>Saves the chosen model. Changes the model only — never the provider.</summary>
    void Save(string model);
}
