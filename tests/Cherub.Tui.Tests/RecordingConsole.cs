namespace Cherub.Tui.Tests;

/// <summary>Scripts input and records output so the shell can be driven without a terminal.</summary>
internal sealed class RecordingConsole : IAgentConsole
{
    private readonly Queue<string?> _input;

    public RecordingConsole(params string?[] input)
    {
        _input = new Queue<string?>(input);
    }

    public List<string> Banners { get; } = [];

    public List<string> Assistant { get; } = [];

    public List<string> Notices { get; } = [];

    public List<string> Errors { get; } = [];

    public List<IReadOnlyList<ToolActivityEntry>> ToolReports { get; } = [];

    public List<string> WorkLabels { get; } = [];

    public List<string> Questions { get; } = [];

    public bool IsInteractive { get; set; } = true;

    void IAgentConsole.Banner(string provider, string model) => Banners.Add($"{provider}/{model}");

    public string? ReadPrompt() => _input.Count > 0 ? _input.Dequeue() : null;

    public string? Ask(string question)
    {
        Questions.Add(question);
        return _input.Count > 0 ? _input.Dequeue() : null;
    }

    public Task<T> WhileWorkingAsync<T>(string label, Func<Task<T>> work)
    {
        WorkLabels.Add(label);
        return work();
    }

    void IAgentConsole.Assistant(string text) => Assistant.Add(text);

    public void ToolActivity(IReadOnlyList<ToolActivityEntry> entries) => ToolReports.Add(entries);

    public void Notice(string message) => Notices.Add(message);

    public void Error(string message) => Errors.Add(message);
}
