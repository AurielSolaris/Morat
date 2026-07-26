# Extending Cherub

Three recipes, one per seam. Each also names the test file to write, since the convention is
one test file per module.

## Add a tool

For a one-off, wrap a lambda with `DelegateTool` and register it. For anything with its own
options, dependencies, or non-trivial logic, write a class.

1. **Implement `ITool`** in `Cherub.Tools` (or a new tool project referencing `Cherub.Core`):

```csharp
public sealed class ClockTool : ITool
{
    public ToolSchema Schema { get; } = ToolSchema.Create(
        "clock",
        "Return the current time. Call this whenever the answer depends on the current date or time.",
        """{ "zone": { "type": "string", "description": "IANA time zone, e.g. Europe/London." } }""");

    public Task<ToolOutcome> InvokeAsync(ToolInvocation invocation, CancellationToken ct = default)
    {
        var zone = invocation.GetString("zone");
        // ... resolve the time ...
        return Task.FromResult(ToolOutcome.Ok(invocation.Id, result));
    }
}
```

2. **Register it** in `Kelim.Assemble`, the one place that decides what the agent carries:

```csharp
var tools = new ToolRegistry(new HttpFetchTool(fetcher), new ClockTool());
```

3. **Test it** in `tests/Cherub.Tools.Tests/.../ClockToolTests.cs`, driving it with
   `ToolInvocation.FromJson(...)`. No model or network is involved.

Guidance: write the description to say *when* to call the tool; return `ToolOutcome.Error` for
recoverable failures so the model can adapt; treat every argument as untrusted (see
`http_fetch`'s `UrlGuard` for the pattern).

### If the tool changes anything

A tool that writes, deletes, or executes must also **implement `IWarded`** and be registered
inside a `WardedTool`, so the operator is asked first:

```csharp
public ShomerRequest? Describe(ToolInvocation invocation) =>
    invocation.GetString("path") is { Length: > 0 } path
        ? new ShomerRequest(ToolName, ToolRisk.Mutating, path, MasoretPreview.OfWrite(content))
        : null;   // unusable arguments: let the tool's own error message answer instead

// in Kelim.Assemble
tools.Add(new WardedTool(new ClockTool(), shomer, policy));
```

`WardedTool` refuses at composition to wrap a tool that cannot describe itself, so this is not
something you can forget silently. Choose the `GrantKey` deliberately: it decides how wide an
"allow always" becomes. See [shomer.md](shomer.md).

## Add a provider

If the service speaks the OpenAI chat-completions protocol, this is a preset, not a project.

1. **Add a preset** to `OpenAIProviders`:

```csharp
public static OpenAIOptions Together(string? apiKey = null) => new()
{
    BaseUrl = "https://api.together.xyz/v1",
    ApiKey = apiKey ?? Environment.GetEnvironmentVariable("TOGETHER_API_KEY"),
};
```

2. **Wire the name** into `ProviderCatalog.Create` and add it to `ProviderCatalog.Names`
   (the list is also what the "unknown provider" error prints, and what `ResolveModel`
   validates against).

3. **Test it** in `tests/Cherub.OpenAI.Tests` with a stub `HttpMessageHandler`, asserting on
   the captured request body — the existing `OpenAIChatModelTests` show the pattern.

If the service is **not** OpenAI-compatible, implement `IAgentModel` directly in a new project
that references `Cherub.Core` (as `Cherub.Anthropic` does), and dispatch to it in
`ProviderCatalog.Create`. Your implementation translates `AgentRequest` to the provider call
and the response back to a `ModelTurn`; the mappers in `Cherub.Anthropic` are the reference.

## Swap the terminal UI

`AgentShell` depends only on `IAgentConsole`, so a different renderer is a new implementation
of that interface — for example a Terminal.Gui full-screen version, or a plain-text console
for logs. Implement the seven members, construct it in `Program.cs` in place of
`SpectreAgentConsole`, and test it (or test `AgentShell` against it) with a recording double
like `RecordingConsole`. Remember to escape untrusted model and tool output before it reaches
any markup renderer.

## Conventions to keep

- **One module per file**, named after it. The exception is a group of behaviourless DTOs
  forming one wire contract (e.g. `OpenAIWire`).
- **One test file per module**, mirroring the source folder layout. Test doubles are modules
  too — own file.
- **Files at or under ~250 lines.** Not a hard limit, but crossing it is a prompt to ask
  whether two modules are hiding in one.
- **Core takes no vendor or UI dependency.** Anything specific lives behind `IAgentModel`,
  `ITool`, or `IAgentConsole`.
