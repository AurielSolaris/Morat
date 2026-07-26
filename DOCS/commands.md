# Commands and settings

## Commands

| Command | Does |
| --- | --- |
| `morat` | Start the interactive session. On first use (no `config.cfg`) runs the setup interview first. |
| `morat setup` | (Re-)run the setup interview and write `config.cfg`. |
| `morat auth` | Report which credential will be used, and flag common traps. Exit 0 when a credential is found with no warnings, non-zero otherwise. |
| `morat repair-env` | Rebuild `.cherub/env.cfg` from `config.cfg`. Reports the state it recovered from. |

Startup also self-heals: if `.cherub/env.cfg` is missing, corrupt, or stale, it is regenerated
before the session starts and a notice is printed. If no Anthropic key is configured (in the
default explicit auth mode), Morat stops at startup with a clear message rather than failing
mid-session.

### In-session commands

| Input | Does |
| --- | --- |
| `/model` | Show the current provider/model. |
| `/model <id>` | Switch the model **and save it to `config.cfg`** so it sticks across restarts. Changes the model only — the provider is left alone (switch that by editing `config.cfg`). The edit preserves your comments where it can, and regenerates `.cherub/env.cfg` in step. |
| `/models [search]` | List the models the provider offers, optionally filtered. Needs a provider that exposes a model list (any OpenAI `/models` endpoint — OpenRouter, OpenAI, Ollama, llama.cpp — or Anthropic). |
| `/usage` | Token usage so far this session (input/output/total, plus cost when the provider reports it, e.g. OpenRouter). |
| `/list` | List saved conversations (newest first) — id, last activity, message count, first-prompt title. See [sessions.md](sessions.md). |
| `/resume <id>` | Reopen a saved conversation and keep talking. A unique prefix of the id works. |
| `/diff [path]` | Review what the agent changed in the working copy, as a unified diff. See [demut.md](demut.md). |
| `/accept [path]` | Apply the working copy to the real project — all of it, or one file. Reports anything that changed underneath. |
| `/reject [path]` | Discard the working copy. The project is never touched. |
| `/changes` | List what the agent has changed on disk this session — number, time, description. |
| `/undo [number]` | Take back the last change, or a numbered one. An undo is itself a change, so it can be undone. See [shomer.md](shomer.md). |
| `/reset` | Clear the transcript and start a new conversation (the old one stays saved). |
| `/help` | List the commands. |
| `/exit` | Quit (as does end-of-input). |

`/model <id>` persists the new model to `config.cfg` (provider untouched); switching provider
still means editing `config.cfg` (or `CHERUB_PROVIDER`) yourself. `/usage` counts what the
model reported — a provider that omits usage is noted as such.

## Settings

Each setting can be written in `config.cfg` or overridden by the matching environment
variable, which takes precedence. Defaults come from `AgentOptions` and `HttpFetchOptions`.

| config.cfg | Environment variable | Default | Meaning |
| --- | --- | --- | --- |
| `provider` | `CHERUB_PROVIDER` | `anthropic` | Backend to use. |
| `model` | `CHERUB_MODEL` | latest Opus (anthropic only) | Model id. Required for non-anthropic providers. |
| `baseUrl` | `CHERUB_BASE_URL` | — | Endpoint for `ollama`, `llamacpp`, `custom`. |
| `apiKeyEnv` | `CHERUB_API_KEY_ENV` | — | Name of the variable holding the API key. |
| `anthropicAuth` | `CHERUB_ANTHROPIC_AUTH` | `explicit` | Anthropic auth policy: `explicit` (key only) or `cli` (opt in to your `ant` login). |
| `effort` | `CHERUB_EFFORT` | `high` | `low` / `medium` / `high` / `xhigh` / `max`. |
| `maxTokens` | `CHERUB_MAX_TOKENS` | 16000 | Max output tokens per turn. |
| `maxIterations` | `CHERUB_MAX_ITERATIONS` | 12 | Max model round trips per run. |
| `thinking` | `CHERUB_THINKING` | true | Adaptive thinking on the model. |
| `temperature` | `CHERUB_TEMPERATURE` | 0.7 | Sampling temperature (OpenAI-protocol providers). Lower is more faithful. |
| `topP` | `CHERUB_TOP_P` | — | Nucleus-sampling cutoff. Sent only when set. |
| `seed` | `CHERUB_SEED` | — | Sampling seed for reproducible runs. |
| `appUrl` | `CHERUB_APP_URL` | — | Site URL sent as the OpenRouter `HTTP-Referer` header. |
| `responseFormat` | `CHERUB_RESPONSE_FORMAT` | — | Force output: `json_object`, `text`, or a raw `response_format` object. |
| `reasoning.effort` | `CHERUB_REASONING_EFFORT` | — | Thinking effort for OpenRouter's `reasoning` map. |
| `reasoning.maxTokens` | `CHERUB_REASONING_MAX_TOKENS` | — | Cap on reasoning tokens. |
| `reasoning.exclude` | `CHERUB_REASONING_EXCLUDE` | — | Drop the reasoning trace from the response. |
| `http.maxResponseBytes` | `CHERUB_HTTP_MAX_RESPONSE_BYTES` | 2097152 | Response body cap for `http_fetch`. |
| `http.timeoutSeconds` | `CHERUB_HTTP_TIMEOUT_SECONDS` | 30 | Request timeout for `http_fetch`. |
| `http.allowPrivateNetwork` | `CHERUB_HTTP_ALLOW_PRIVATE_NETWORK` | false | Allow the agent to reach loopback/RFC1918/metadata addresses. |
| `http.allowedHosts` | `CHERUB_HTTP_ALLOWED_HOSTS` | (any) | Comma-separated host allow-list for `http_fetch`. |
| `workspace.staged` | `CHERUB_STAGED` | true | Agent writes into a working copy you review, rather than straight to the project. |
| `shomer.consentTimeoutSeconds` | `CHERUB_CONSENT_TIMEOUT_SECONDS` | 30 | How long a consent prompt waits before declining for you. |
| `shomer.alwaysAllow` | `CHERUB_ALWAYS_ALLOW` | (none) | Grant keys never to ask about: `fs_write`, `fs_edit`, `shell_run:git`. |
| `shomer.shell` | `CHERUB_SHELL` | false | Offer `shell_run` to the model at all. |
| `shomer.shellTimeoutSeconds` | `CHERUB_SHELL_TIMEOUT_SECONDS` | 60 | Kill a command that runs longer than this. |
| — | `CHERUB_DEBUG` | false | Dump the exact OpenAI-protocol request/response to stderr for troubleshooting. Env-only. |

There is also a direct key resolution the table doesn't show: `CHERUB_API_KEY` is read as the
fallback bearer key for the OpenAI-protocol providers, and the Anthropic `ANTHROPIC_*`
variables are read by the SDK directly — see [authentication.md](authentication.md).

## Precedence recap

process environment → `.cherub/env.cfg` → built-in default. A set-but-blank environment
variable is treated as absent. See [configuration.md](configuration.md).
