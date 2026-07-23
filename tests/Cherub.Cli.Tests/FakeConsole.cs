using Cherub.Tui;

namespace Cherub.Cli.Tests;

/// <summary>Scripts answers and records output so wizard/command flows run without a terminal.</summary>
internal sealed class FakeConsole : IAgentConsole
{
    private readonly Queue<string?> _answers;

    public FakeConsole(params string?[] answers)
    {
        _answers = new Queue<string?>(answers);
    }

    public bool IsInteractive { get; set; } = true;

    public List<string> Questions { get; } = [];

    public List<string> Notices { get; } = [];

    public List<string> Errors { get; } = [];

    public bool IsInteractiveConsole => IsInteractive;

    public void Banner(string provider, string model) { }

    public string? ReadPrompt() => Next();

    public string? Ask(string question)
    {
        Questions.Add(question);
        return Next();
    }

    public Task<T> WhileWorkingAsync<T>(string label, Func<Task<T>> work) => work();

    public void Assistant(string text) { }

    public void ToolActivity(IReadOnlyList<ToolActivityEntry> entries) { }

    public void Notice(string message) => Notices.Add(message);

    public void Error(string message) => Errors.Add(message);

    private string? Next() => _answers.Count > 0 ? _answers.Dequeue() : null;
}
