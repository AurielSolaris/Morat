# Morat documentation

Morat is an agentic AI tool in C#: one agent loop, many model providers, pluggable tools,
and a terminal front end. This directory is the reference; the top-level
[`README.md`](../README.md) is the quick start and [`CLAUDE.md`](../CLAUDE.md) is the
contributor's working guide.

> **Names.** *Morat* is the product. *Cherub* is its guardian system — the VFS and the web
> handler that keep file and network access safe — and remains the internal name for namespaces
> (`Cherub.*`), the `.cherub` state directory, `CHERUB_*` variables, and the `cherub` command.
> *angel* is the pre-release codename (v0.1–v1.0).

## Contents

| Document | Covers |
| --- | --- |
| [architecture.md](architecture.md) | Projects, the three seams, how a turn flows through the loop |
| [configuration.md](configuration.md) | `config.cfg`, `.cherub/env.cfg`, JSONX, precedence, `repair-env` |
| [providers.md](providers.md) | The provider matrix and how to add one |
| [authentication.md](authentication.md) | Anthropic's five credential methods, `cherub auth`, secrets policy |
| [tools.md](tools.md) | The tool contract, `http_fetch`, the file tools, their security model |
| [vfs.md](vfs.md) | The virtual filesystem — the privacy layer that hides host paths |
| [sessions.md](sessions.md) | Conversation history: `/list`, `/resume`, `.cherub/conversations` |
| [tui.md](tui.md) | The `IAgentConsole` seam and the Spectre.Console renderer |
| [extending.md](extending.md) | Recipes: add a tool, add a provider, swap the UI |
| [commands.md](commands.md) | Every CLI command and every setting |
| [building.md](building.md) | Build configurations, the performance posture, testing |

## The one-paragraph tour

`Cherub.Core` owns the agent loop and depends on nothing. It talks to the outside world
through three interfaces: `IAgentModel` (a model backend), `ITool` (a capability), and — in
the front end — `IAgentConsole` (the terminal). Everything provider-specific, tool-specific,
or UI-specific lives behind one of those three, so the core never sees a vendor SDK or a
rendering library. `Cherub.Cli` is the composition root that wires a concrete model, the
tools, the config, and the console together.

## A principle worth stating up front

Morat's own system prompt forbids the model from inventing facts, citations, or APIs. The
codebase holds itself to the same bar: where a value cannot be known (another vendor's
default model id, for instance) it asks rather than guesses. That is why every provider
except Anthropic requires you to name a model, and why these docs describe only what the
code actually does.
