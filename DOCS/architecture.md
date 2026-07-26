# Architecture

## Projects

```
src/
  Cherub.Core        Agent loop, transcript, tool contracts, prompts. No dependencies.
  Cherub.Anthropic   IAgentModel over the native Claude Messages API + credential resolution.
  Cherub.OpenAI      IAgentModel over the OpenAI chat-completions protocol.
  Cherub.Shomer      The watchman — consent before anything changes. Depends on Core alone.
  Cherub.Tools       Built-in tools (http_fetch, the fs_* family, shell_run) + Masoret, Ma'aseh.
  Cherub.Vfs         Virtual filesystem — privacy layer that hides host paths from the agent.
                     Also Demut (the working copy), Kiyum (applying it), Havdalah (diffs),
                     Meraglim (search), Zikaron (change journal), Seter (path redaction).
  Cherub.Sessions    Conversation history stored under .cherub/conversations.
  Cherub.Config      config.cfg parsing, env.cfg generation, settings resolution.
  Cherub.Tui         IAgentConsole and the Spectre.Console renderer behind it.
  Cherub.Cli         Composition root and command dispatch.
```

Together, `Cherub.Vfs`, `Cherub.Shomer`, and the web handler in `Cherub.Tools` form **Cherub**,
the guardian system the product (**Morat**) is named around — the layer that hides host paths,
refuses unsafe file and network access, and asks before anything on the machine changes.

The dependency direction is strict and one-way. `Cherub.Core` references nothing. Each
provider, the tools, the config, and the TUI reference only `Cherub.Core`. `Cherub.Cli`
references everything and is the only place concrete types are chosen.

```
                 ┌────────────┐
                 │ Cherub.Cli │  (composition root)
                 └─────┬──────┘
      ┌────────┬───────┼────────┬─────────┬────────┐
      ▼        ▼       ▼        ▼         ▼        ▼
  Anthropic  OpenAI  Tools   Config     Tui    (all →)
      └────────┴───────┴────────┴─────────┴──────► Cherub.Core
```

## The three seams

Everything that varies is expressed as an interface in `Cherub.Core` (or, for the UI, in
`Cherub.Tui`). The core programs against the interface; `Cherub.Cli` supplies the
implementation.

| Seam | Interface | Implementations |
| --- | --- | --- |
| Model backend | `IAgentModel` | `AnthropicAgentModel`, `OpenAIChatModel` |
| Capability | `ITool` | `HttpFetchTool`, `FileReadTool`, `FileWriteTool`, `FileListTool`, `DelegateTool` |
| Terminal | `IAgentConsole` | `SpectreAgentConsole` |

Two more seams live in `Cherub.Tui`, satisfied by `Cherub.Cli` adapters: `IModelStore`
(persist the `/model` choice to `config.cfg`) and `IConversationStore` (save and reload
conversations — see [sessions.md](sessions.md)), plus `IChangeLedger` (what the agent has
changed, and how to undo it) and `IWorkspaceDraft` (what it has changed in the working copy, and
whether that becomes real — see [demut.md](demut.md)). The file tools sit over
`IVirtualFileSystem` in `Cherub.Vfs`, which is layered rather than singular — see
[vfs.md](vfs.md).

A fourth seam guards the machine: `IShomer` asks for consent and `IWarded` is how a tool
describes the consent one call needs. `WardedTool` composes the two around any mutating tool,
and `Kelim` in `Cherub.Cli` is the single place that decides which tools get wrapped — see
[shomer.md](shomer.md).

The rule: **Core must never take a dependency on a vendor SDK or a UI
library.** If something specific is needed inside the loop, it belongs behind one of these
three interfaces. This is what makes providers and the renderer swappable, and what makes
the loop testable with a scripted model and a recording console.

## The agent loop

`Agent.ContinueAsync` (in `Cherub.Core/Agents/Agent.cs`) is the whole loop:

1. Send the transcript, the tool schemas, and the options to the `IAgentModel`.
2. Append the assistant's `ModelTurn` to the transcript.
3. If the turn requested no tools, return — the run is complete.
4. Otherwise run every requested tool, collect one `ToolOutcome` per call, and append them
   all in a **single** user message. (Splitting tool results across messages trains a model
   to stop making parallel calls, so they are deliberately batched.)
5. Repeat, up to `AgentOptions.MaxIterations`.

```
 prompt
   │
   ▼
┌──────────────┐   tools requested    ┌───────────────┐
│ model turn   │ ───────────────────► │ run all tools │
│ (IAgentModel)│                      │ (IToolRegistry)│
└──────┬───────┘ ◄─────────────────── └───────────────┘
       │            results appended
       │ no tools requested
       ▼
   AgentResult (text, full transcript, iterations, stop reason)
```

### Failure is a result, not a crash

A tool that throws, or that the model names but the registry doesn't hold, becomes a
`ToolOutcome` with `IsError = true` and is handed back to the model to react to. The loop
does not abort. The one exception is cancellation, which propagates.

### Bounded, so it can't spin

`MaxIterations` (default 12) caps model round trips. If the model is still calling tools when
the cap is reached, the run ends with `AgentStopReason.IterationLimit` and returns the last
assistant text it produced.

## Core types

| Type | Role |
| --- | --- |
| `AgentMessage` | One transcript turn: text, tool calls, and/or tool results. Factory methods `FromUser`, `FromAssistant`, `FromToolResults`. |
| `MessageRole` | `User` or `Assistant`. |
| `ModelTurn` | One model response: text, the tool calls it made, and its stop reason. |
| `ToolInvocation` | A model's request to run a tool — id, name, and the raw JSON input. Helpers `GetString`, `Bind<T>`, `FromJson`. |
| `ToolOutcome` | The result of one tool call handed back to the model. `Ok` / `Error`. |
| `ToolSchema` | Provider-neutral tool declaration: name, description, JSON `properties`, required fields. |
| `AgentOptions` | Model id, system prompt, max tokens, max iterations, effort, thinking toggle. |
| `AgentRequest` | What a backend receives: the transcript snapshot, the tool schemas, the options. |
| `AgentResult` | What a run returns: final text, full transcript, iteration count, stop reason. |

### A note on the transcript snapshot

`Agent` passes a **copy** of the message list to each `IAgentModel` call, not the live list.
Handing the live list across the boundary would let a backend observe later mutations and
would make any request the backend retained read as the wrong turn. This was a real defect
caught by a test; the snapshot is the fix and must stay.
