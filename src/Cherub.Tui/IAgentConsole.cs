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

    /// <summary>Runs work while showing a spinner, so a long turn does not look hung.</summary>
    Task<T> WhileWorkingAsync<T>(string label, Func<Task<T>> work);

    void Assistant(string text);

    void ToolActivity(IReadOnlyList<ToolActivityEntry> entries);

    void Notice(string message);

    void Error(string message);
}
