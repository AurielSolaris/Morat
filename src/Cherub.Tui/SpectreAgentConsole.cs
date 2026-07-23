using Spectre.Console;

namespace Cherub.Tui;

/// <summary>
/// Spectre.Console rendering. Chosen over a full widget toolkit for startup time and a
/// small dependency closure; the <see cref="IAgentConsole"/> seam is what keeps that
/// reversible.
/// </summary>
public sealed class SpectreAgentConsole : IAgentConsole
{
    private readonly IAnsiConsole _console;

    public SpectreAgentConsole(IAnsiConsole? console = null)
    {
        _console = console ?? AnsiConsole.Console;
    }

    // Keyed off stdin, not Spectre's ANSI-capability flag: the question is whether a typed
    // answer can be read, and some valid terminals report Interactive=false for the spinner.
    public bool IsInteractive => !Console.IsInputRedirected;

    public void Banner(string provider, string model)
    {
        _console.Write(new Rule(
            $"[bold]{Escape(Cherub.Core.Branding.Product.ToLowerInvariant())}[/] "
            + $"[dim]{Escape(Cherub.Core.Branding.ReleaseCodename)} · {Escape(provider)}/{Escape(model)}[/]")
        {
            Justification = Justify.Left,
        });
        _console.MarkupLine("[dim]/help for commands · /model to switch · /usage for tokens · /exit quits[/]");
        _console.WriteLine();
    }

    public string? ReadPrompt()
    {
        _console.Markup("[bold green]›[/] ");
        return Console.ReadLine();
    }

    public string? Ask(string question)
    {
        _console.MarkupLine($"[bold]{Escape(question)}[/]");
        _console.Markup("[bold green]›[/] ");
        return Console.ReadLine();
    }

    public async Task<T> WhileWorkingAsync<T>(string label, Func<Task<T>> work)
    {
        // A non-interactive terminal (piped input, CI) has no spinner to animate, and
        // Status() there emits redraw noise into the captured output.
        if (!_console.Profile.Capabilities.Interactive)
        {
            return await work();
        }

        return await _console.Status()
            .Spinner(Spinner.Known.Dots)
            .StartAsync(label, _ => work());
    }

    public void Assistant(string text)
    {
        _console.WriteLine();
        _console.Write(new Panel(Escape(text))
        {
            Border = BoxBorder.Rounded,
            Padding = new Padding(1, 0, 1, 0),
            Expand = true,
        });
        _console.WriteLine();
    }

    public void ToolActivity(IReadOnlyList<ToolActivityEntry> entries)
    {
        if (entries.Count == 0)
        {
            return;
        }

        var table = new Table { Border = TableBorder.SimpleHeavy, Expand = true };
        table.AddColumn("[dim]tool[/]");
        table.AddColumn("[dim]result[/]");

        foreach (var entry in entries)
        {
            table.AddRow(
                Escape(entry.Name),
                entry.Failed ? $"[red]{Escape(entry.Detail)}[/]" : $"[green]{Escape(entry.Detail)}[/]");
        }

        _console.Write(table);
    }

    public void Notice(string message) => _console.MarkupLine($"[dim]{Escape(message)}[/]");

    public void Error(string message) => _console.MarkupLine($"[red]{Escape(message)}[/]");

    /// <summary>Model and tool output is untrusted text; unescaped '[' would break rendering.</summary>
    private static string Escape(string value) => Markup.Escape(value);
}
