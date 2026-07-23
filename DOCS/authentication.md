# Authentication

## Principle: Morat never uses a credential you didn't give it

The Anthropic SDK, left to itself, will scavenge a credential from the environment — an
`ANTHROPIC_API_KEY`, but also an OAuth profile from an Anthropic CLI login (Claude Code, or
`ant auth login`) or workload identity federation. Using someone's personal Claude login
without them asking is a privacy problem and can spend against their account. So **Morat
does not rely on that auto-resolution by default.** It uses only a key you explicitly point
it at, and if there is none it stops with a clear message rather than silently reaching for
whatever is lying around.

No secret is stored anywhere. Config names the *variable* that holds the key; the value is
read from the environment at run time.

## Anthropic auth modes

Set `anthropicAuth` in `config.cfg` (or `CHERUB_ANTHROPIC_AUTH`).

### `explicit` — the default

Morat uses only an API key it can resolve from your settings, in this order:

1. `CHERUB_API_KEY`
2. the variable named by `apiKeyEnv` / `CHERUB_API_KEY_ENV`
3. `ANTHROPIC_API_KEY`

If none is set, Morat **fails fast at startup** — before the session, not with a mid-turn
401 — and tells you what to set. It never falls through to an `ant` profile or federation.

`AnthropicClientFactory` enforces this: in explicit mode it refuses to construct a keyless
client (which is the only thing that would let the SDK auto-resolve), so ambient
scavenging cannot happen even by accident.

### `cli` — opt-in

If you *want* Morat to use an Anthropic CLI login (Claude Code or `ant auth login`),
federation, or an ambient token, set `anthropicAuth: "cli"`. Only then does the SDK's full
auto-resolution run, and Morat fails fast at startup if no such credential is found. This is
the path that supports all five SDK methods:

> The SDK reads the credential store under the Anthropic config directory
> (`%APPDATA%\Anthropic` / `~/.config/anthropic`). `ant auth login` writes there; whether a
> given Claude Code login lands in that same store isn't guaranteed, so run `cherub auth` to
> confirm what Morat can actually see. If in doubt, the API-key path (`explicit`) is the
> reliable one.

| Order | Method | How it's supplied |
| --- | --- | --- |
| 1 | API key | `ANTHROPIC_API_KEY` |
| 2 | Auth token | `ANTHROPIC_AUTH_TOKEN` — a bearer token, e.g. from `ant auth print-credentials --access-token` |
| 3 | Named OAuth profile | `ANTHROPIC_PROFILE`, stored by `ant auth login` |
| 4 | Workload identity federation | four `ANTHROPIC_*` federation vars (for CI) |
| 5 | Default OAuth profile | the profile on disk under the config directory |

In `cli` mode, `AnthropicCredentialResolver` **mirrors** the SDK's precedence to explain the
choice and warn about the silent traps below. It is a mirror, not the mechanism — its output
is advisory and nothing gates construction on it, so a mirror/SDK disagreement can never turn
a working login into a refusal.

### `cherub auth`

Prints which method will be used and any warnings. In explicit mode it names the variable the
key came from (never the key); in `cli` mode it runs the full SDK diagnosis:

```
$ cherub auth
provider: anthropic
auth:     API key from ANTHROPIC_API_KEY (explicit mode)
```

Exit code is 0 when a credential is found and there are no warnings, non-zero otherwise — so
it works as a scriptable pre-flight check.

### The silent traps `cli` mode warns about

These all come from the SDK's documented behaviour and are easy to hit:

- **An empty-but-set key still wins.** `ANTHROPIC_API_KEY=""` outranks every other method and
  authenticates with an empty key. Unset it — don't blank it — to fall through to a profile.
- **Key and token together is a 400.** If both `ANTHROPIC_API_KEY` and `ANTHROPIC_AUTH_TOKEN`
  are set, the SDK sends both headers and the API rejects the request. Unset one.
- **A named profile that isn't logged in is an error, not a fall-through.** If
  `ANTHROPIC_PROFILE` names a profile with no stored credential, resolution does not quietly
  move on to federation or the default profile — it fails. The warning tells you to run
  `ant auth login --profile <name>`.
- **Partial federation never activates.** Federation needs all four of
  `ANTHROPIC_FEDERATION_RULE_ID`, `ANTHROPIC_ORGANIZATION_ID`, `ANTHROPIC_SERVICE_ACCOUNT_ID`,
  and `ANTHROPIC_IDENTITY_TOKEN_FILE` (or `ANTHROPIC_IDENTITY_TOKEN` inline). Set some but not
  all and it silently won't engage; the warning names what's missing.

The environment-variable names are centralised in `AnthropicEnvironmentNames`, and the
resolution is tested against an in-memory `IAnthropicEnvironment` so precedence is covered
without touching real credentials.

## Other providers

The OpenAI-protocol providers use a single bearer key, resolved by
`SettingsResolver.ResolveApiKey`:

1. If `config.cfg` set `apiKeyEnv` (→ `CHERUB_API_KEY_ENV`), read the variable it names.
2. Otherwise read `CHERUB_API_KEY`.

`OpenAIProviders` also falls back to each vendor's conventional variable
(`OPENAI_API_KEY`, `GEMINI_API_KEY`, `MISTRAL_API_KEY`, `OPENROUTER_API_KEY`) when no key is
passed. `ollama` and `llamacpp` need no key at all.

`cherub auth` reports these too:

```
$ cherub auth          # provider: openrouter, key present
provider: openrouter
auth:     bearer token from MY_OR_KEY
```

## Secrets policy

No secret is ever written to `config.cfg` or `.cherub/env.cfg`. The config names the
**variable** holding the key; the value is read from the process environment at run time.
`EnvConfigBuilder` records `CHERUB_API_KEY_ENV` (the name) and never a key.
