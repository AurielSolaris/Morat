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

    public int? Choose(string title, string body, IReadOnlyList<string> choices, TimeSpan timeout)
    {
        // No one to ask means no consent. Returning null rather than blocking is what stops a
        // piped or CI run from hanging forever on a question that will never be answered.
        if (!IsInteractive || choices.Count == 0)
        {
            return null;
        }

        _console.WriteLine();
        _console.Write(new Panel(Escape(body))
        {
            Header = new PanelHeader($" [bold yellow]{Escape(title)}[/] "),
            Border = BoxBorder.Heavy,
            BorderStyle = new Style(Color.Yellow),
            Padding = new Padding(1, 0, 1, 0),
            Expand = true,
        });

        var keys = string.Join("  ", choices.Select((c, i) => $"[bold]{i + 1}[/] {Escape(c)}"));
        _console.MarkupLine($"{keys}   [dim](no answer in {timeout.TotalSeconds:0}s declines)[/]");

        var chosen = ReadChoice(choices.Count, timeout);
        _console.WriteLine();
        return chosen;
    }

    // Console.ReadKey cannot be cancelled, so the wait is a poll. 40ms is imperceptible to a
    // human and this only ever runs while the agent is already stopped waiting for an answer,
    // so the idle cost is irrelevant next to the round trip that produced the question.
    private static int? ReadChoice(int count, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;

        while (DateTime.UtcNow < deadline)
        {
            if (!Console.KeyAvailable)
            {
                Thread.Sleep(40);
                continue;
            }

            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Escape)
            {
                return null;
            }

            var picked = key.KeyChar - '1';
            if (picked >= 0 && picked < count)
            {
                return picked;
            }
        }

        return null;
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

    public void Diff(string unifiedDiff)
    {
        _console.WriteLine();

        foreach (var line in unifiedDiff.ReplaceLineEndings("\n").Split('\n'))
        {
            var colour = line.Length == 0 ? "dim" : line[0] switch
            {
                '+' => "green",
                '-' => "red",
                '@' => "cyan",
                ' ' => "dim",
                _ => "bold",   // the per-file heading
            };

            _console.MarkupLine($"[{colour}]{Escape(line)}[/]");
        }

        _console.WriteLine();
    }

    public void Notice(string message) => _console.MarkupLine($"[dim]{Escape(message)}[/]");

    public void Error(string message) => _console.MarkupLine($"[red]{Escape(message)}[/]");

    /// <summary>Model and tool output is untrusted text; unescaped '[' would break rendering.</summary>
    private static string Escape(string value) => Markup.Escape(value);
}
