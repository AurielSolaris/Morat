# Ma'aseh — running commands

*Hebrew מעשה, a deed — a thing actually done, as against a thing said.*

`shell_run` gives the agent everything your account can do. It is **off by default**:

```jsonc
"shomer": { "shell": true }
```

The watchman makes execution safe to *use*; whether an agent may run commands on this machine
at all is a decision, not a default. When it is off the tool is not registered, so the model is
never offered it.

## What runs, and where

The command line goes to the host's shell — `cmd.exe /c` on Windows, `/bin/sh -c` elsewhere —
with the working directory set to a mount's real directory. `MaasehOptions.Shell` points it
somewhere else if your project needs pwsh or bash, though the agent will then be writing for
that shell.

| Argument | Required | Meaning |
| --- | --- | --- |
| `command` | yes | The command line, interpreted by the host's shell. |
| `mount` | no | Virtual mount to run in. Defaults to the first. |
| `timeoutSeconds` | no | Overrides `shomer.shellTimeoutSeconds`. |

A non-zero exit is reported as a **successful tool call carrying a failure**: the tool did its
job, the command is what failed, and the model needs the output to see why.

## Seter — covering host paths

*Hebrew סתר, a covering or hiding place (Psalm 91:1).*

Shell output is the hole in the VFS privacy guarantee. A compiler error names the real
directory; a stack trace names it again. `Seter` rewrites every recognised mount root back into
its virtual name on the way out, so `pwd` answers `/work` and a diagnostic reads
`/work/src/A.cs`. Nested mounts are covered innermost-first, or the outer root would rewrite a
prefix and leave the rest of the path exposed.

It is a best effort over free text, not a proof. A program that prints a path in some form we
do not recognise will still leak it — which is one more reason execution is gated, and one more
reason it is off unless you turn it on.

## Commands do not see the working copy

`shell_run` executes against the **real project**, so a build or a test run will not see edits
still sitting in the [working copy](demut.md). The consent prompt says so when changes are
pending, and the agent is told the same in its system prompt — accept the changes first if the
command should see them.

This is the one place the overlay's cheapness costs something. See
[demut.md](demut.md#the-honest-limitation) for why it is not fixed by copying the tree.

## Bounds

- **Consent per program.** `shell_run` files its standing grant under the program being run
  (`shell_run:git`), so approving `git` forever is not approving `rm` forever.
- **Timeout.** 60 seconds by default. On expiry the whole process tree is killed — a shell that
  spawned a build leaves children holding the pipes open otherwise.
- **Output cap.** 20,000 characters per stream. Past the cap the pipe is still drained without
  keeping anything: a process whose pipe fills blocks forever instead of exiting, so abandoning
  the read would turn every noisy command into a timeout.
- **stdin is closed immediately.** A command that prompts reads end-of-input instead of waiting
  on a human who is not there and burning its whole budget doing it.
- **Operator cancellation is not a timeout.** Ctrl-C propagates; only an expired budget reports
  itself as one.

## The seam

`IMaasehRunner` is the interface the tool depends on, so `ShellRunTool` is testable without
spawning processes — and so a sandboxed or remote implementation can be dropped in later
without touching anything above it. `MaasehRunner` deliberately has no way to ask whether a
command *should* run; that belongs entirely to [the watchman](shomer.md).
