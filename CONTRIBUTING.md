# Contributing to Morat

Thanks for wanting to help. Morat is small and opinionated on purpose; these notes are what
keep it that way.

## AI contributions are welcome

This project is itself built with AI assistance, so **AI-generated and AI-assisted
contributions are explicitly accepted** — no need to hide it, and no penalty for it. Use
whatever tools you like.

There is one non-negotiable condition, and it applies equally to human and AI work:

> **Every contribution must be tested and verified. Untested or unverified changes are
> rejected — no exceptions.**

"The model wrote it" is never evidence that code works. Neither is "it looks right." The bar
is the same for everyone: it builds, the tests pass, and new behaviour comes with tests that
would fail without the change. If you cannot demonstrate that a change works, it does not go
in.

## What "tested and verified" means here

- **It builds clean.** `dotnet build -c Release` with no new warnings.
- **The whole suite is green.** `dotnet test -c Release` passes. Run it yourself and say so in
  the PR — paste or summarise the result. Do not claim a run you did not do.
- **New behaviour has new tests.** Add a test that fails before your change and passes after.
  Bug fixes get a regression test that reproduces the bug.
- **Claims are grounded.** Don't assert an API, a flag, or a behaviour you haven't checked
  against the code or the docs — the same rule Morat's own system prompt lives by. If you're
  unsure, say so in the PR rather than presenting a guess as fact.

A change that touches behaviour with no test, or whose PR can't show the suite passing, will
be sent back regardless of who or what wrote it.

## House conventions

These are enforced in review (they are also described in `DOCS/`):

1. **One module per file**, named after it. The only exception is a group of behaviourless
   DTOs forming a single wire contract (see `src/Cherub.OpenAI/OpenAIWire.cs`).
2. **One test file per module**, mirroring the source folder layout under `tests/`. Test
   doubles are modules too — own file.
3. **Files at or under ~250 lines.** Not a hard limit; crossing it is a prompt to ask whether
   two modules are hiding in one.
4. **No secrets, ever.** Config stores the *name* of an API-key environment variable, never a
   key. Don't add anything that writes a credential to disk. See
   [DOCS/authentication.md](DOCS/authentication.md).
5. **Keep the core clean.** `Cherub.Core` depends on nothing. Anything vendor- or UI-specific
   lives behind `IAgentModel`, `ITool`, or `IAgentConsole` — see
   [DOCS/architecture.md](DOCS/architecture.md).
6. **Comments earn their place.** Keep a comment that records a gotcha, a constraint, or why a
   non-obvious choice was made; drop narration of what the code already says.

Naming: the product is **Morat**; **Cherub** is its guardian system (the VFS and the web
handler) and the internal name used by namespaces (`Cherub.*`), the `.cherub` directory, and
`CHERUB_*` variables. The command and binary are `morat`. Keep user-facing text as Morat and
code identifiers as Cherub.

## Submitting a change

1. Fork and branch.
2. Make the change with its tests.
3. Run `dotnet test -c Release` and confirm it is green.
4. Open a PR that says **what** changed, **why**, and **how you verified it** (which tests you
   added, and that the suite passes). Noting AI assistance is welcome but not required.

New tool, provider, or UI? Start from the recipes in [DOCS/extending.md](DOCS/extending.md).
Building or packaging? See [build.ps1](build.ps1) / [install.ps1](install.ps1) and
[DOCS/building.md](DOCS/building.md).
