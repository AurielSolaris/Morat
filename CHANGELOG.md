# Changelog

All notable changes to Morat are recorded here.

The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow
[Semantic Versioning](https://semver.org/spec/v2.0.0.html). Releases in the 0.x line carry the
pre-release codename **angel**; the public API is not stable until 1.0.

## [0.2.0] — 2026-07-26 "angel"

The release that decides what the agent is allowed to do, and how you find out before it does it.
Nothing on your machine changes without you reading it first, and editing a file no longer means
asking a model to reproduce the whole thing from memory.

### Added

#### The working copy — `Demut`

- The agent's writes land in a **working copy** of the project rather than in the project. It
  reads, searches and edits through that copy, so its own changes are visible to it immediately,
  while your files stay untouched until you accept them.
- `/diff [path]`, `/accept [path]`, `/reject [path]` — review as a unified diff, apply, or
  discard. A turn that leaves changes staged says so unprompted.
- **Conflict detection on accept.** Every file is re-read and compared against what was there
  when the agent first touched it. A file you edited yourself mid-session is reported and left
  alone rather than overwritten, and one conflict never blocks the other files.
- A file too large to have been snapshotted is reviewable but never acceptable — we cannot show
  what accepting would destroy, so we do not destroy it.
- Implemented as a copy-on-write overlay, not an eager copy: a copy would cost the whole tree at
  startup and go stale the moment you edited a file in your own editor.
- `Havdalah`, a line-diff engine with prefix/suffix trimming, so a one-line change in a
  20,000-line file is compared as a one-line change.
- Setting: `workspace.staged` / `CHERUB_STAGED`, on by default.

#### The watchman — `Shomer`

- New `Cherub.Shomer` project: a consent gate in front of anything that changes the machine.
  Tools describe the permission they need (`IWarded`); `WardedTool` puts it to the operator, and
  the model cannot tell a gated tool from an ungated one.
- Allow once, allow for the session, or refuse. **An unanswered prompt declines** after 30
  seconds, so walking away from a running agent is safe.
- Standing grants are keyed by the tool — or, for commands, by the program — so approving `git`
  forever is not approving `rm` forever.
- Settings: `shomer.consentTimeoutSeconds`, `shomer.alwaysAllow`. Grants live in `config.cfg`, not
  the generated `env.cfg`, so `repair-env` cannot silently revoke them.

#### Anchored editing — `Masoret`

- `fs_edit` replaces an exact piece of a file and leaves the rest byte for byte, instead of asking
  a model to reproduce a whole file to change one line.
- `fs_read` now reports each file's **siman**, a short SHA-256 revision mark. `fs_edit` requires
  it back and refuses a stale one, so an edit written against a copy that has moved on fails
  loudly rather than clobbering newer work.
- Refusals are specific and actionable: stale mark, absent anchor, or ambiguous anchor.
- Anchors quoted with `\n` still match a CRLF file.

#### Search — `Meraglim`

- `fs_glob` finds files by name; `fs_grep` searches contents and returns `path:line: text`.
- Glob syntax (`Tavnit`): `*`, `**`, `?`, `[a-z]`, `[!abc]`. Unanchored patterns match anywhere in
  a path; a leading `/` anchors at a mount root.
- Binary files, build output and dependency directories are skipped; results report when they
  were cut short; model-supplied patterns carry a match timeout.

#### Command execution — `Ma'aseh`

- `shell_run` runs a command in the project directory. **Off unless you turn it on**
  (`shomer.shell`), always gated by the watchman, and warned about when the working copy has
  changes a command will not see.
- `Seter` rewrites host paths back into virtual ones in captured output, so `pwd` answers `/work`
  and the VFS privacy promise survives shell use.
- Output capped, process tree killed on timeout, stdin closed so a prompting command cannot hang.

#### Undo — `Zikaron`

- Every write that reaches disk is journalled. `/changes` lists what the agent has done this
  session; `/undo [number]` takes it back. An undo is itself journalled, so it can be undone.
- Journalling is a filesystem decorator rather than per-tool logic, so a tool added later is
  undoable without knowing it.

### Changed

- **File writes are no longer prompted individually** when the working copy is on (the default).
  Staging harms nothing, and `/accept` is consent at a better granularity than a stream of
  per-write approvals. Set `workspace.staged: false` for the previous behaviour.
- `fs_read` output now ends with a siman footer. It is clearly delimited and is not part of the
  file.
- The system prompt gained `MishmeretPrompt`: search before reading file by file, edit rather than
  rewrite, quote the siman back, treat a refusal as final, and do not claim staged work is live.
- `IVirtualFileSystem` gained `DeleteAsync`. Host-side only — no tool exposes deletion to the
  model; it exists so undo can take back a file the agent created.
- `IAgentConsole` gained `Choose` (a decision with a timeout) and `Diff` (unified-diff rendering).
- `AgentShell` grew two optional seams, `IChangeLedger` and `IWorkspaceDraft`, and its
  conversation and change commands moved into their own modules.
- `WardedTool` now implements `IWarded` and passes the inner description through, so wrapping a
  tool does not hide what it would ask for.
- `Kelim` is the single composition point that decides which tools exist and which are gated.

### Documentation

- New: [`DOCS/demut.md`](DOCS/demut.md), [`DOCS/shomer.md`](DOCS/shomer.md),
  [`DOCS/masoret.md`](DOCS/masoret.md), [`DOCS/search.md`](DOCS/search.md),
  [`DOCS/shell.md`](DOCS/shell.md).
- The subsystem naming scheme — Hebrew names for what each guardian subsystem does — is recorded
  in `CLAUDE.md`, along with the note that the Pseudo-Dionysian celestial hierarchy is reserved
  for release candidates.

### Known limitations

- `shell_run` executes against the real project, so a build will not see changes still staged in
  the working copy. The consent prompt warns you, and the agent is told the same. Fixing it
  properly means materialising the copy, which reintroduces every cost the overlay avoids.
- Mount containment does not resolve symlinks. Mount only directories you would let the agent read
  wholesale.

## [0.1.0] — 2026-07-24 "angel"

First cut: an agentic loop with a provider-neutral core.

### Added

- **Agent loop** (`Cherub.Core`) with no dependencies — transcript, tool contracts, token usage,
  and three seams: `IAgentModel`, `ITool`, `IAgentConsole`.
- **Providers**: Anthropic over its native Messages API; OpenAI, Gemini's compatibility layer,
  Mistral, OpenRouter, Ollama and llama.cpp over one OpenAI chat-completions implementation.
- **Anthropic authentication, privacy first.** Explicit-key-only by default: Morat never uses a
  credential you did not give it, and refuses to build a keyless client that would let the SDK
  scavenge your CLI login. `cli` mode is opt-in. `morat auth` diagnoses what it can find.
- **Virtual filesystem** (`Cherub.Vfs`) — `fs_read`, `fs_write`, `fs_list` addressed by virtual
  path only, with the host location hidden by design, traversal refused at parse time, and no host
  path in any error message.
- **`http_fetch`** through a built-in `HttpClient` — no dependency on `curl` or `wget`. Scheme
  allow-list, private-network refusal (including the cloud metadata endpoint), per-hop redirect
  re-validation, response cap, timeout.
- **Configuration**: `config.cfg` in JSONX (JSONC + JSONL) as the hand-edited source of truth, and
  a generated `.cherub/env.cfg` carrying a hash of what it was built from, so stale and corrupt
  are both detectable and both recover by regenerating. No secret is written to either file.
- **Grounding**: `GroundedAnswerPrompt` composed into every run — verify, cite, or decline.
- **TUI** on Spectre.Console behind the `IAgentConsole` seam, with `/model`, `/models`, `/usage`,
  `/reset`, `/help`.
- **Sessions**: conversations saved under `.cherub/conversations`, with `/list` and `/resume`.
- First-run setup interview, `morat setup`, `morat auth`, `morat repair-env`.
- Ships as `morat.exe`, with a Windows installer and MIT licence.

[0.2.0]: https://github.com/AurielSolaris/Morat/releases/tag/v0.2.0
[0.1.0]: https://github.com/AurielSolaris/Morat/releases/tag/v0.1.0
