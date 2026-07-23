# Cherub — working conventions

An agentic AI tool in C#. Provider-neutral core, pluggable model backends, pluggable tools.

**Names.** The product is **Morat** (Hebrew *morah*, “teacher”) — use it in user-facing text
(banner, persona, README, DOCS). **Cherub** is the guardian system: the VFS (`Cherub.Vfs`) and the
web handler (`Cherub.Tools` HTTP fetch + `UrlGuard`) that keep file and network access safe — and
it remains the internal name for namespaces, the `.cherub` state dir, `CHERUB_*` variables, and the
`cherub` command. **angel** is the pre-release codename (v0.1–v1.0). Single source of truth for the
display names is `Cherub.Core.Branding`.

## The three rules

1. **One module per file.** A class, interface, enum, or record contract gets its own file,
   named after it. The only sanctioned exception is a group of behaviourless DTOs that form
   a single wire contract (see `Cherub.OpenAI/OpenAIWire.cs`).
2. **One test file per module.** `src/X/Foo.cs` is exercised by `tests/X.Tests/FooTests.cs`,
   mirroring the source folder layout. Test doubles are modules too — own file, no exceptions.
3. **Keep files at or under 250 lines.** Not a hard limit; a file crossing it is a prompt to
   ask whether two modules are hiding in one, not a reason to compress the code.

## Comments

Before a release, strip commentary that only narrates what the code already says. Keep a
comment when it records something the reader cannot see: a gotcha, a constraint the API
forces on us, why the non-obvious option was taken, or a defect that a change prevents.
Doc comments on public types stay — they are the API surface, not narration.

## Build configurations

- **Debug** — unoptimized, full symbols, `DEBUG`/`TRACE` defined. Failures should be loud
  and the debugger's view should match the source.
- **Release** — `Optimize`, tiered compilation with dynamic PGO, ReadyToRun on publish.

.NET has no `-O2`; RyuJIT does not expose GCC-style optimization levels. The settings above
are the equivalent middle ground. Trimming and full AOT stay off — they trade reliability
for size, and the JSON contracts here are exactly the pattern trimming breaks.

## Performance

The hot path in this tool is network I/O against a model API, so measure before optimizing;
CPU micro-optimization in the loop is noise next to a single round trip. The habits that do
carry their weight here, and are already applied:

- Size collections when the count is known; avoid re-materializing the transcript per turn.
- `ArrayPool` for transfer buffers, capped reads instead of `ReadAllBytes`-style calls.
- `StringBuilder` for anything built in a loop.
- Dictionary lookups for tool dispatch; no linear scans.
- `async`/`await` for I/O only — nothing here is CPU-bound.
- LINQ is fine in mapping code over small collections; keep it out of anything hot.

Profile before adding complexity, and leave a comment saying what the measurement was.

## Architecture

```
Cherub.Core        no dependencies. Agent loop, transcript, tool contracts, prompts.
Cherub.Anthropic   IAgentModel over the native Claude Messages API.
Cherub.OpenAI      IAgentModel over the OpenAI chat-completions protocol.
Cherub.Tools       built-in tools (HTTP fetch, virtual-filesystem read/write/list).
Cherub.Vfs         virtual filesystem — privacy layer hiding host paths behind virtual mounts.
Cherub.Config      config.cfg parsing, env.cfg generation, settings resolution.
Cherub.Tui         IAgentConsole and the Spectre.Console rendering behind it.
Cherub.Cli         composition root and command dispatch.
```

`IAgentModel` is the provider seam, `ITool` is the capability seam, and `IAgentConsole` is
the rendering seam. Core must never take a dependency on a vendor SDK or a UI library — if
something specific is needed, it belongs behind one of those three interfaces.

## Configuration

Two files, with one direction of flow:

- `config.cfg` — **user-facing, hand-edited, the source of truth.** JSONX: JSONC (comments,
  trailing commas) plus JSONL (several top-level objects, later ones overriding earlier ones
  key by key, so a local tweak can be an appended line).
- `.cherub/env.cfg` — **generated, program-facing, disposable.** Flat `KEY=VALUE` using the
  same names as the `CHERUB_*` environment variables, so the agent reads one vocabulary
  whichever layer a value came from.

env.cfg carries a SHA-256 of the config.cfg it was built from, so missing, corrupt, and
stale are all detectable and all recover the same way — regenerate. `cherub repair-env` does
it on demand and startup does it automatically. It is written through a temp file so an
interrupted write cannot leave the half-file the command exists to fix. **Nothing may live
only in env.cfg**; anything not derivable from config.cfg would be destroyed by a repair.

Precedence: process environment > `.cherub/env.cfg` > built-in defaults.

**No secrets in either file.** config.cfg names the environment variable holding the API key
(`apiKeyEnv`); the value is read from the process environment at run time.

## TUI

Spectre.Console, chosen against Terminal.Gui on measured dependency closure (3 direct deps
vs 12, the latter pulling a syntax-highlighting engine and a JSON config stack into
startup). The `IAgentConsole` seam is what keeps that reversible — if full-screen panes with
focus management are ever needed, a Terminal.Gui implementation drops in behind it.

Model and tool output is untrusted text: escape it before it reaches a markup renderer.

## Providers

Anthropic uses its own SDK. Everything else — OpenAI, Gemini's compatibility layer, Mistral,
OpenRouter, Ollama, llama.cpp — speaks the OpenAI chat-completions protocol over plain HTTP,
so they share one implementation and differ only by `OpenAIOptions`. Adding a compatible
service means adding a preset to `OpenAIProviders`, not a new project.

Only Anthropic has a default model id. For every other provider `CHERUB_MODEL` is required:
guessing at another vendor's catalogue would be exactly the fabrication the agent's own
system prompt forbids.

## Anthropic authentication — privacy first

**Cherub must never use a credential the user didn't give it.** The SDK, left alone,
scavenges the environment *and the user's `ant auth login` OAuth profile / federation* — using
someone's personal login without asking is a privacy violation and can spend against their
account. So Cherub defaults to explicit-key-only.

Two modes, set via `anthropicAuth` (`CHERUB_ANTHROPIC_AUTH`), parsed into `AnthropicAuthMode`:

- **`explicit` (default)** — use only a key resolved from Cherub's settings (`CHERUB_API_KEY`,
  the `apiKeyEnv`-named variable, or `ANTHROPIC_API_KEY`). If none, `ProviderCatalog` throws at
  startup with a clear message — a fail-fast, never a mid-turn 401.
  `AnthropicClientFactory` **refuses to build a keyless client** in this mode, which is the
  only thing that would let the SDK auto-resolve; that's the load-bearing guarantee.
- **`cli` (opt-in)** — the user has chosen to let the SDK auto-resolve their profile /
  federation / token. Only here is a keyless client constructed.

`AnthropicCredentialResolver` mirrors the SDK precedence to power `cherub auth`'s diagnosis in
`cli` mode. It is a mirror, not the mechanism — advisory only, nothing gates construction on
it (a divergence must not turn a working login into a refusal).

**No secret is ever written to disk.** Config stores the *name* of the key variable
(`apiKeyEnv`); the value is read from the environment at run time. First-run setup
(`FirstRunSetup`) asks for that variable name, never a key.

## Grounding

`GroundedAnswerPrompt` is the house epistemic policy — verify, cite, or decline. It is
composed into the system prompt for every run. If you change it, change its test.

`VirtualFilesystemPrompt` is the companion how-to for the file tools: it tells the agent that
files are reached only through virtual paths, that the host path is hidden by design, and how
to discover mounts and read/write. `RuntimeConfiguration.Agent` appends it after the grounding
policy. Same rule — if you change the wording, change its test. See [DOCS/vfs.md](DOCS/vfs.md).
