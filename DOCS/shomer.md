# Shomer — the watchman

*Hebrew שומר, keeper. The part of Cherub that asks before anything on your machine changes.*

Reads run silently. Anything that reaches out of the agent's sandbox is put to you first, and a
prompt nobody answers declines. Both halves matter: asking about every read would train you to
approve without looking, and letting silence mean yes would make walking away from a running
agent unsafe.

> **With the [working copy](demut.md) on — the default — file writes are not individually
> gated.** They change nothing anyone owns, and `/accept` is the consent step, at a better
> granularity. What the watchman still gates is `shell_run`, which cannot be staged. Set
> `workspace.staged: false` and per-write prompts come back.

## The shape of it

| Type | Job |
| --- | --- |
| `IShomer` | Asks for consent. Must always return — a blocked prompt is a hung agent. |
| `ShomerRequest` | Which tool, how far it reaches, what it touches, and the preview you read. |
| `ShomerVerdict` | `Deny`, `Allow`, `AllowAlways`. |
| `ToolRisk` | `ReadOnly` (never asked about), `Mutating`, `Executing`. |
| `ShomerPolicy` | Which risks need asking about, plus the standing grants for this session. |
| `IWarded` | Implemented by a tool that can describe the consent one specific call needs. |
| `WardedTool` | The `ITool` decorator that puts the request to the watchman before running. |
| `ConsoleShomer` | The interactive implementation, in `Cherub.Tui`. |
| `SealedGate` / `OpenGate` | Refuse everything / permit everything, for unattended runs. |

`WardedTool` passes the inner tool's schema straight through, so **the model cannot tell a
gated tool from an ungated one**. Consent is a property of the host, not something the agent
can negotiate away by rephrasing a call.

Wrapping a tool that does not implement `IWarded` throws at composition rather than at the
moment of use. A tool that cannot describe itself would otherwise have to be waved through or
blocked outright, and both are the wrong answer.

## Why the tool writes its own request

Only the tool knows what a useful preview looks like — the diff `fs_edit` is about to apply,
the command line `shell_run` is about to execute. `Describe` returning `null` means "this call
needs no consent", which also covers arguments too malformed to act on: the tool's own error
message is better than anything the watchman could have written.

## Standing grants

"Allow for the rest of this session" files a grant under `ShomerRequest.Key`. Tools choose the
granularity, because only the tool knows what a safe blanket answer looks like:

- File tools are content to be trusted by name — `fs_write`, `fs_edit`.
- `shell_run` narrows the key to the program: `shell_run:git`. **Saying yes to `git` forever
  must not be saying yes to `rm` forever.**

Grants live in memory and die with the process. To make one permanent, put it in `config.cfg`:

```jsonc
"shomer": {
  "alwaysAllow": ["fs_edit", "shell_run:git"],
}
```

They live in `config.cfg` rather than the generated `.cherub/env.cfg` because a `repair-env`
would otherwise silently revoke them, and you would be asked again without knowing why.

## What a denial tells the model

> Denied by the operator: 'fs_write' on /work/a.txt was not permitted. Do not retry it —
> explain what you wanted to do and ask how to proceed.

Phrased vaguer, a model reads a denial as a transient failure and spends the rest of its
iteration budget retrying. `MishmeretPrompt` reinforces it from the other side: a refusal is
final, and rerouting around one is forbidden.

## Undo — the Zikaron ledger

*Hebrew זכרון, remembrance — the book of it, Malachi 3:16.*

`ZikaronFileSystem` decorates `IVirtualFileSystem` and snapshots what each write displaces.
Wrapping the filesystem rather than teaching each tool to journal means **a tool cannot forget
to be undoable**, including tools added later.

- `/changes` lists what the agent has changed this session.
- `/undo` takes back the last one; `/undo 3` takes back a numbered one.
- An undo is itself a write, so it is journalled too and can be undone in turn.

An entry records whether the file existed beforehand, which is what separates "the agent
created this" (undo deletes it) from "the agent overwrote this" (undo restores it). A file that
existed but was too large to snapshot is marked unrecoverable, and undo refuses rather than
deleting something it cannot put back.

The ledger holds 100 entries and lives only as long as the session. It is for taking back the
change you just watched happen; version control is what keeps history.

## Settings

| config.cfg | Environment variable | Default | Meaning |
| --- | --- | --- | --- |
| `workspace.staged` | `CHERUB_STAGED` | true | Stage writes in a working copy instead of prompting per write. |
| `shomer.consentTimeoutSeconds` | `CHERUB_CONSENT_TIMEOUT_SECONDS` | 30 | Wait before declining for you. |
| `shomer.alwaysAllow` | `CHERUB_ALWAYS_ALLOW` | (none) | Grant keys never to ask about. |
| `shomer.shell` | `CHERUB_SHELL` | false | Offer `shell_run` to the model at all. |
| `shomer.shellTimeoutSeconds` | `CHERUB_SHELL_TIMEOUT_SECONDS` | 60 | Kill a command after this long. |

See [shell.md](shell.md) for why execution is off by default.
