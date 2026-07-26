namespace Cherub.Tui;

/// <summary>
/// Everything the shell needs from a terminal. Keeping this narrow is what makes the
/// rendering library swappable — nothing above this interface knows about Spectre.
/// </summary>
public interface IAgentConsole
{
    /// <summary>
    /// False when input is piped or the terminal can't prompt (CI). First-run setup needs
    /// this: it must not block on a question no one can answer.
    /// </summary>
    bool IsInteractive { get; }

    void Banner(string provider, string model);

    /// <summary>Reads a line of input. Returns null at end of input.</summary>
    string? ReadPrompt();

    /// <summary>Asks a question and reads one line of input. Null at end of input.</summary>
    string? Ask(string question);

    /// <summary>
    /// Puts a decision to the operator and returns the index of the answer they picked, or null
    /// when nobody answered before <paramref name="timeout"/>, they dismissed the prompt, or
    /// there is no one there to ask. Callers must treat null as the safe answer — an unattended
    /// terminal has consented to nothing.
    /// </summary>
    /// <param name="body">Untrusted text; implementations escape it before rendering.</param>
    int? Choose(string title, string body, IReadOnlyList<string> choices, TimeSpan timeout);

    /// <summary>Runs work while showing a spinner, so a long turn does not look hung.</summary>
    Task<T> WhileWorkingAsync<T>(string label, Func<Task<T>> work);

    void Assistant(string text);

    void ToolActivity(IReadOnlyList<ToolActivityEntry> entries);

    /// <summary>
    /// Renders a unified diff. Its own method because a diff is the one thing here where the
    /// shape of a line carries meaning, and dimming it uniformly throws that away.
    /// </summary>
    void Diff(string unifiedDiff);

    void Notice(string message);

    void Error(string message);
}
