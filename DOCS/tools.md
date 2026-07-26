# Tools

A tool is a capability the model can invoke. Tools implement `ITool` and are looked up by
name in an `IToolRegistry`.

## The contract

```csharp
public interface ITool
{
    ToolSchema Schema { get; }
    Task<ToolOutcome> InvokeAsync(ToolInvocation invocation, CancellationToken cancellationToken = default);
}
```

- **`ToolSchema`** declares the tool provider-neutrally: a name, a description, the JSON
  `properties` object for its input, and the list of required fields. Each backend translates
  it to its own wire format (`AnthropicToolMapper`, `OpenAIMessageMapper`).
- **`ToolInvocation`** is the model's request: an id, the tool name, and the raw JSON input.
  Read arguments with `GetString(name)` or bind the whole object with `Bind<T>()`.
- **`ToolOutcome`** is what goes back to the model: `ToolOutcome.Ok(id, text)` or
  `ToolOutcome.Error(id, message)`. An error is a normal result the model can react to.

The description matters: the model chooses when to call a tool from it, so be prescriptive
about *when* to call, not just what it does.

## The registry

`ToolRegistry` is the default `IToolRegistry`: case-sensitive, insertion-ordered, and it
rejects a duplicate name. `Add` returns the registry so calls chain.

```csharp
var tools = new ToolRegistry(new HttpFetchTool(fetcher));
```

If the model names a tool the registry doesn't hold, the loop returns an error outcome for
that call rather than throwing — see [architecture.md](architecture.md).

## DelegateTool

The shortest path from a function to a tool, for capabilities that don't warrant their own
class:

```csharp
var tool = DelegateTool.FromText(
    ToolSchema.Create("clock", "Return the current UTC time in ISO-8601."),
    _ => DateTime.UtcNow.ToString("O"));
```

`DelegateTool.FromText` wraps a synchronous function; the `DelegateTool` constructor takes a
full `async` handler with a cancellation token.

## http_fetch

The one built-in tool. It retrieves a URL through a built-in `HttpClient` — **no dependency
on `curl` or `wget` being installed**, which matters for a tool that has to run wherever it's
deployed. `HttpFetchTool` exposes it to the model as `http_fetch`; `HttpFetcher` is the
implementation, behind the `IHttpFetcher` seam so it can be tested without a network.

### Arguments

| Argument | Required | Meaning |
| --- | --- | --- |
| `url` | yes | Absolute `http://` or `https://` URL. |
| `method` | no | `GET` (default), `HEAD`, `POST`, `PUT`, `PATCH`, `DELETE`. |
| `body` | no | Request body, sent only for methods that take one. |
| `content_type` | no | Content-Type for the body (default `application/json`). |
| `headers` | no | Extra request headers. |

### Security model

The agent chooses these URLs, so every one is treated as untrusted input. `HttpFetcher` and
`UrlGuard` enforce, by default:

- **Scheme allow-list** — only `http` and `https`. `file://`, `ftp://`, etc. are refused.
- **Private-network refusal** — a host that resolves to a loopback, link-local, RFC1918,
  carrier-grade-NAT, or multicast address is rejected. This specifically blocks the cloud
  metadata endpoint (`169.254.169.254`). Override only with `http.allowPrivateNetwork` for
  trusted local development.
- **Optional host allow-list** — `http.allowedHosts`, empty by default (any public host).
- **Response cap** — the body is read through a byte cap (`http.maxResponseBytes`, default
  2 MiB) so a large response can't exhaust memory; the result is flagged `Truncated`.
- **Manual redirects** — redirects are followed by hand, and **each hop is re-validated**
  against every check above, up to `MaxRedirects`. A redirect to a private address is caught.
- **Timeout** — `http.timeoutSeconds`, default 30.

Binary responses are not decoded as text; the tool reports the byte count and media type
instead.

These map from `config.cfg`'s `http` section through `RuntimeConfiguration.Http` to
`HttpFetchOptions`. See [configuration.md](configuration.md).

## The file and search tools — the virtual filesystem

The file tools never hand the model a real path. They go through a **virtual filesystem**
(`Cherub.Vfs`) whose whole purpose is privacy: the agent addresses files by virtual path only,
and the host location on disk stays on this side of the seam. See [vfs.md](vfs.md) for the
design; the tool surface is:

| Tool | Required | Does | Reaches disk |
| --- | --- | --- | --- |
| `fs_list` | — | List a virtual directory. `/` lists the mounts themselves. Defaults to `/`. | — |
| `fs_glob` | `pattern` | Find files by name. See [search.md](search.md). | — |
| `fs_grep` | `pattern` | Search file contents, returning `path:line: text`. | — |
| `fs_read` | `path` | Return a text file's contents, plus its siman. | — |
| `fs_edit` | `path`, `siman`, `expect`, `replacement` | Replace an exact piece of a file. See [masoret.md](masoret.md). | on `/accept` |
| `fs_write` | `path`, `content` | Write a text file, creating parent directories. | on `/accept` |
| `shell_run` | `command` | Run a command. Off unless enabled — see [shell.md](shell.md). | on approval |

Reads are never gated. `shell_run` always is — see [shomer.md](shomer.md).

`fs_edit` and `fs_write` land in a [working copy](demut.md) you review with `/diff` and apply
with `/accept`, which is why they are not gated per call; the accept step is the approval. With
`workspace.staged: false` they write straight through and are wrapped in a `WardedTool` instead,
so each one is put to you individually. Either way every write that reaches disk is journalled,
so `/undo` can take it back.

A path looks like `/work/src/Foo.cs`: the first segment is a **mount** name, the rest is the
path inside it, always `/`-separated. The agent discovers mounts with `fs_list` on `/` — it is
never told, and can never derive, the host directory a mount points at.

### Security model

The agent picks these paths, so each is untrusted, the same posture as `http_fetch`:

- **No path escapes its mount** — `..`, redundant `.`/`//`, and a smuggled `\` are normalised
  or rejected at parse time, and the resolved host path is re-checked to be under the mount
  root as a backstop.
- **No host path ever leaks** — every error names the virtual path; `IOException` /
  `UnauthorizedAccessException` messages (which carry the real path) are deliberately swallowed
  and replaced with a virtual-only message.
- **Read/write caps** — one call is bounded by `VfsOptions` (1 MiB read, 1 MiB write, 1000
  listing entries by default), so a call can't pull an unbounded file into the transcript.
- **Nothing changes the project unreviewed** — writes and edits land in a working copy the
  operator reads as a diff and accepts, and `shell_run` is put to them with a preview before it
  runs. An unanswered prompt declines. See [demut.md](demut.md) and [shomer.md](shomer.md).
- **Edits are anchored** — `fs_edit` refuses unless the agent quotes back the revision mark
  from its own read, so an edit written against a stale copy fails instead of clobbering newer
  work. See [masoret.md](masoret.md).

## Adding a tool

See [extending.md](extending.md).
