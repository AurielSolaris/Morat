# Configuration

## First run

Morat does not pick up ambient credentials on its own, so the first use is a deliberate,
user-driven step. When there is no `config.cfg`, running `cherub` (in an interactive
terminal) starts a short interview — provider, model, and how to authenticate — and writes
your answers to `config.cfg`. **No API key is entered or stored**: you give the *name* of the
environment variable that holds it.

Re-run the interview any time with `cherub setup`. In a non-interactive context (piped input,
CI) there is nothing to prompt, so it instead tells you to create `config.cfg` or copy
[`config.cfg.example`](../config.cfg.example).

## The two files

Morat has two configuration files with one direction of flow between them.

| File | Audience | Edited by | Format |
| --- | --- | --- | --- |
| `config.cfg` | you | you | JSONX (JSONC + JSONL) |
| `.cherub/env.cfg` | the runtime and the agent | generated | flat `KEY=VALUE` |

`config.cfg` is the **source of truth**. `.cherub/env.cfg` is **generated from it** and holds
nothing that isn't derivable from it, so it can be deleted and rebuilt at any time.

## config.cfg — the user-facing file

### JSONX

JSONX is JSONC plus JSONL: JSON with comments and trailing commas, and optionally several
top-level objects (typically one per line). It is parsed by `Cherub.Config/Jsonx`.

- **Comments** — `//` line comments and `/* */` block comments.
- **Trailing commas** — allowed after the last member of an object or array.
- **Multiple objects** — several top-level `{ ... }` objects merge in order; a later object
  overrides an earlier one key by key. This is what lets a temporary tweak be a single
  appended line rather than an edit:

```jsonc
{ "provider": "anthropic", "effort": "high" }
{ "effort": "low" }   // just for now
```

Merge rules (`JsonxMerge`): objects merge key by key; scalars replace; **arrays replace
rather than concatenate**, so a later document can shorten a list — appending would make
removal impossible. An explicit `null` clears a value.

Only top-level objects are valid documents. A bare array or scalar at the top level is a
`JsonxException`.

### Settings

```jsonc
{
  // anthropic | openai | gemini | mistral | openrouter | ollama | llamacpp | custom
  "provider": "anthropic",

  // Required for every provider except anthropic (which defaults to its latest Opus).
  "model": "claude-opus-4-8",

  // Endpoint for ollama, llamacpp, and custom.
  "baseUrl": "http://localhost:11434/v1",

  // The NAME of the env var holding the API key — never the key itself.
  "apiKeyEnv": "OPENROUTER_API_KEY",

  // Anthropic only: "explicit" (default, key only) or "cli" (opt in to your ant login).
  "anthropicAuth": "explicit",

  "effort": "high",        // low | medium | high | xhigh | max
  "maxTokens": 16000,
  "maxIterations": 12,
  "thinking": true,

  // Sampling — OpenAI-protocol providers only (Anthropic ignores these).
  "temperature": 0.7,      // default 0.7, not the provider's 1.0; lower = more faithful
  // "topP": 1.0,
  // "seed": 42,
  // "appUrl": "https://github.com/AurielSolaris/Morat",  // OpenRouter HTTP-Referer
  // "responseFormat": "json_object",                     // or "text", or a raw object
  // "reasoning": { "effort": "medium", "maxTokens": 2048, "exclude": false },

  "http": {
    "maxResponseBytes": 2097152,
    "timeoutSeconds": 30,
    "allowPrivateNetwork": false,
    "allowedHosts": [],    // empty = any public host
  },
}
```

Every field is optional. An absent field falls back to the built-in default. The mapping
from these names to `CherubConfig` lives in `ConfigLoader`; the full table of settings and
their `CHERUB_*` variables is in [commands.md](commands.md).

## .cherub/env.cfg — the generated file

`env.cfg` is a flat `KEY=VALUE` file using the same names as the `CHERUB_*` environment
variables, so the agent and the runtime read one vocabulary whether a value arrived from the
environment or from a file. It is produced by `EnvConfigBuilder` from a `CherubConfig`.

```
# GENERATED FILE - do not edit by hand.
# ...
# source-sha256: aae0b029...

CHERUB_EFFORT=high
CHERUB_HTTP_ALLOW_PRIVATE_NETWORK=false
CHERUB_MAX_ITERATIONS=12
CHERUB_MODEL=claude-opus-4-8
CHERUB_PROVIDER=anthropic
CHERUB_THINKING=true
```

The `source-sha256` line records a hash of the `config.cfg` it was built from. That is how
a fresh file is told from a stale one.

### Why it's regeneratable — and must stay so

`env.cfg` is disposable by design. The invariant (from `CLAUDE.md`): **nothing may live only
in env.cfg.** Anything not derivable from `config.cfg` would be destroyed by a repair, so if
you find yourself wanting to store something only in `env.cfg`, it belongs in `config.cfg`.

`EnvRepair` classifies the file (`EnvHealth`):

| State | Meaning | Recovery |
| --- | --- | --- |
| `Healthy` | Parses, and its hash matches `config.cfg`. | Used as-is. |
| `Missing` | No file. | Regenerated. |
| `Corrupt` | Present but unparseable (hand-edited, truncated). | Regenerated. |
| `Stale` | Parses, but was built from a different `config.cfg`. | Regenerated. |

Startup calls `EnvRepair.LoadOrRepair`, which regenerates on anything but `Healthy` and
prints which state it recovered from. `cherub repair-env` forces a rebuild on demand.

The write goes through a temp file and an atomic move, so an interrupted write cannot leave
the half-file that corruption recovery exists to fix.

## Precedence

`SettingsResolver` resolves each setting across the layers, highest first:

1. **The process environment** — an explicit `CHERUB_*` variable always wins, so a one-off
   override never requires editing a file.
2. **`.cherub/env.cfg`** — the generated values.
3. **Built-in defaults** — the fallbacks passed at each call site.

An environment variable that is set but blank does **not** mask a file value; it is treated
as absent.

```sh
# config.cfg says provider=anthropic; run once against a local model without editing it
CHERUB_PROVIDER=ollama CHERUB_MODEL=llama3.1 cherub
```

## Secrets

Neither file ever holds a secret. `config.cfg` names the environment variable that holds the
API key (`apiKeyEnv` → `CHERUB_API_KEY_ENV`); the value is read from the process environment
at run time by `SettingsResolver.ResolveApiKey`. See [authentication.md](authentication.md).
