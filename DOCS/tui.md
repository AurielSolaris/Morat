# Terminal UI

The front end talks to the terminal through one narrow interface, `IAgentConsole`. Keeping it
narrow is what makes the rendering library swappable — nothing above the interface knows about
the concrete renderer.

## The seam

```csharp
public interface IAgentConsole
{
    void Banner(string provider, string model);
    string? ReadPrompt();                                    // null at end of input
    Task<T> WhileWorkingAsync<T>(string label, Func<Task<T>> work);
    void Assistant(string text);
    void ToolActivity(IReadOnlyList<ToolActivityEntry> entries);
    void Notice(string message);
    void Error(string message);
}
```

`AgentShell` is the read-eval-print loop and depends only on this interface and `Agent`. It
handles the `/reset` and `/exit` commands, carries the transcript across turns, summarises the
tool calls for each turn, and turns a backend failure into an `Error` without ending the
session. It is fully tested against a `RecordingConsole` — no terminal required.

## The renderer

`SpectreAgentConsole` implements the seam with [Spectre.Console](https://spectreconsole.net):
a banner rule, a rounded panel for each answer, a table of tool activity, and a spinner while
a turn is in flight.

### Why Spectre.Console

The brief asked for an ncurses-like library: fast startup, minimal dependencies, good layout
primitives, cross-platform, maintainable. The choice was made on measured NuGet dependency
data, not reputation:

| Package | Direct dependencies |
| --- | --- |
| Spectre.Console | 3 |
| Terminal.Gui | 12 (incl. a TextMate syntax-highlighting engine and a `Microsoft.Extensions.Configuration` stack) |

Terminal.Gui is the closer ncurses analogue, but it pulls a syntax-highlighting engine and a
JSON config stack into process startup — which loses on the "fast startup" and "minimal
dependencies" criteria for a tool that agents launch repeatedly. Spectre.Console gives panels,
tables, status spinners, and rules with three dependencies. The `IAgentConsole` seam keeps the
decision reversible: if full-screen panes with focus management are ever needed, a Terminal.Gui
implementation drops in behind the interface with no change above it.

## Untrusted output

Model and tool output is untrusted text. `SpectreAgentConsole` escapes every such string
before it reaches the markup renderer, so a stray `[` in a response can't break rendering or
inject markup. Long tool results are truncated to a single line in the activity table.

## Non-interactive terminals

`WhileWorkingAsync` checks whether the console is interactive. Under piped input or in CI there
is no spinner to animate, and rendering one would emit redraw noise into captured output — so
in that case the work simply runs without the status display.
