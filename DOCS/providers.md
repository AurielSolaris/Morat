# Providers

A provider is an `IAgentModel` implementation. Morat ships two, and the second covers six
services because they share one wire protocol.

## The matrix

| `provider` | Backend | Model id required? | API key | `baseUrl` |
| --- | --- | --- | --- | --- |
| `anthropic` | Claude Messages API (native SDK) | No — defaults to latest Opus | see [authentication.md](authentication.md) | no |
| `openai` | OpenAI chat completions | Yes | `OPENAI_API_KEY` | no |
| `gemini` | Gemini OpenAI-compat layer | Yes | `GEMINI_API_KEY` | no |
| `mistral` | Mistral chat completions | Yes | `MISTRAL_API_KEY` | no |
| `openrouter` | OpenRouter | Yes | `OPENROUTER_API_KEY` | no |
| `ollama` | Ollama OpenAI-compat endpoint | Yes | none | optional |
| `llamacpp` | llama.cpp server | Yes | none | optional |
| `custom` | Any OpenAI-compatible endpoint | Yes | optional | **required** |

The presets live in `OpenAIProviders`; the dispatch from a name to a concrete model is
`ProviderCatalog.Create`.

## Two backends, by design

**Anthropic** uses its official SDK (`AnthropicAgentModel`), because that SDK also carries
the credential resolution described in [authentication.md](authentication.md).

**Everything else** speaks the OpenAI chat-completions protocol over plain HTTP
(`OpenAIChatModel`) — no vendor SDK per service. OpenAI, Gemini's compatibility layer,
Mistral, OpenRouter, Ollama, and llama.cpp all expose that same protocol, so one
implementation covers them and they differ only by an `OpenAIOptions` value. Adding a
compatible service is a preset in `OpenAIProviders`, not a new project.

### What `OpenAIOptions` captures

The per-service differences are all data:

| Field | Why it varies |
| --- | --- |
| `BaseUrl` | The endpoint root. |
| `ApiKey` | Bearer token; null for local servers that don't authenticate. |
| `UseMaxCompletionTokens` | Newer OpenAI models require `max_completion_tokens`; most others only understand `max_tokens`. |
| `SendReasoningEffort` | Only OpenAI reasoning models accept `reasoning_effort`. |
| `Temperature` / `TopP` / `Seed` | Sampling controls. `Temperature` defaults to 0.7 (not the provider's 1.0) for more faithful tool use. |
| `Reasoning*` / `ResponseFormat` | OpenRouter's `reasoning` map and a forced `response_format`. |
| `Headers` | OpenRouter's attribution headers (`X-Title`, and `HTTP-Referer` from `appUrl`), a vendor project id, etc. |
| `Debug` | Dump the exact request/response to stderr (`CHERUB_DEBUG`) for troubleshooting. |

These generation controls come from `config.cfg` (see [commands.md](commands.md) for the full
list) and are sent only when set — except `Temperature`, which is always sent at its 0.7
default. `OpenAIChatModel` is resilient to the rough edges of local models: a provider that
returns an error with HTTP 200 is surfaced, and malformed tool-call argument JSON (which small
local models sometimes emit) is passed through as `{ "_raw": "..." }` so the tool can report a
useful error instead of the loop dying.

## Why only Anthropic has a default model

Picking a default model id for another vendor would mean guessing at its catalogue — the
same fabrication the agent's own system prompt forbids. So for every provider except
`anthropic`, `ResolveModel` requires you to set `model` (via `config.cfg` or `CHERUB_MODEL`)
and fails with a clear message if you don't.

## Examples

```jsonc
// Claude — nothing else required if you have run `ant auth login` or set ANTHROPIC_API_KEY
{ "provider": "anthropic" }
```

```jsonc
// A local model through Ollama
{ "provider": "ollama", "model": "llama3.1", "baseUrl": "http://localhost:11434/v1" }
```

```jsonc
// OpenRouter, key held in a variable you name
{ "provider": "openrouter", "model": "anthropic/claude-3.5-sonnet", "apiKeyEnv": "OPENROUTER_API_KEY" }
```

```jsonc
// Any other compatible endpoint
{ "provider": "custom", "model": "my-model", "baseUrl": "https://my-host/v1", "apiKeyEnv": "MY_KEY" }
```

To add a provider, see [extending.md](extending.md).
