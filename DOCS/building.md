# Building, performance, and testing

## Build configurations

Two configurations, with opposite priorities. The settings live in `Directory.Build.props`.

### Debug — loud and debuggable

- `Optimize` off, so the debugger's view matches the source.
- Full symbols; `DEBUG` and `TRACE` defined.

Failures in development should be verbose. Release is where that is traded for speed.

### Release — fast but reliable

- `Optimize` on.
- Tiered compilation with dynamic PGO (`TieredPGO`), so hot paths are re-jitted with real
  profile data.
- ReadyToRun on publish (`Cherub.Cli`), so startup doesn't pay JIT cost on every run.
- Trimming and full AOT stay **off**: they trade reliability for size, and the JSON contracts
  in the providers are exactly the pattern trimming breaks.

### On "-O2"

The brief asked for `-O2`. .NET has no such flag — RyuJIT does not expose GCC/Clang-style
optimization levels. The Release profile above is the equivalent "fast but reliable middle
ground", and that reasoning is recorded in a comment in `Directory.Build.props` so it isn't
re-litigated.

```sh
dotnet build -c Release
dotnet run --project src/Cherub.Cli -c Release
dotnet publish src/Cherub.Cli -c Release   # ReadyToRun, framework-dependent
```

## Performance posture

The hot path is network I/O against a model API, so a single round trip dwarfs any CPU
micro-optimization in the loop. The rule is **measure before optimizing**, and leave a comment
saying what the measurement was.

The habits that carry their weight here are already applied: collections sized when the count
is known; `ArrayPool` for transfer buffers with capped reads instead of `ReadAllBytes`;
`StringBuilder` for anything built in a loop; dictionary lookups for tool dispatch;
`async`/`await` for I/O only; LINQ kept out of anything hot.

## Testing

```sh
dotnet test -c Release
```

Every module has a mirroring test file (`src/X/Foo.cs` → `tests/X.Tests/FooTests.cs`), and
test doubles are modules too. The design makes the whole system testable without a network or
a real terminal:

- `IAgentModel` → a scripted model replays fixed turns and records requests.
- `IHttpFetcher` / `HttpMessageHandler` → stub handlers serve canned responses.
- `IAnthropicEnvironment` → an in-memory environment exercises credential precedence.
- `IAgentConsole` → a recording console captures shell output.

Coverage spans the agent loop, the tool contract, the HTTP fetcher and its URL guard, the
OpenAI wire mapping, JSONX parsing and merging, env.cfg generation and repair, settings
precedence, credential resolution, and the shell.

## Conventions

The three practices the project is built on, from `CLAUDE.md`:

1. **One module per file.**
2. **One test file per module.**
3. **Files at or under ~250 lines** (a soft limit).

Before a release, comments are trimmed to those that record something the reader can't see —
a gotcha, an API constraint, why the non-obvious path was taken, or a defect a change
prevents. Doc comments on public types stay; they are the API surface, not narration.
