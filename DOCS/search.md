# Meraglim — searching the tree

*Hebrew מרגלים, the scouts sent to search out the land (Numbers 13). They go and report back;
they do not bring the land with them.*

Reading a directory's worth of files to find one line spends the context the actual work needs.
`fs_glob` finds files by name, `fs_grep` finds lines by pattern, and both report in virtual
paths only.

## Two tools

| Tool | Required | Optional | Returns |
| --- | --- | --- | --- |
| `fs_glob` | `pattern` | `path` | Matching virtual paths, one per line |
| `fs_grep` | `pattern` | `files`, `path`, `ignoreCase` | `path:line: text` |

`fs_grep`'s `pattern` is a regular expression; `files` is a glob narrowing which files are
searched. Both are read-only, so **neither reaches the watchman** — an agent that has to ask
permission to look around learns to stop looking.

## Tavnit — the glob syntax

*Hebrew תבנית, a pattern or mould.*

| Form | Matches |
| --- | --- |
| `*` | Any run of characters within one path segment |
| `**` | Across segments; `src/**/x` also matches `src/x` |
| `?` | Exactly one character, not `/` |
| `[abc]` `[a-z]` `[!abc]` | A character class, negated with `!` |

A pattern without a leading `/` matches the **tail** of a path, so `*.cs` finds every C# file
rather than only those at a mount root. Start with `/` to anchor: `/work/*.cs` matches files
directly in `/work` and nothing deeper.

Matching ignores case by default. Virtual paths span mounts that may sit on filesystems
disagreeing about case, and a search that silently misses a file because a model typed
`readme.md` is worse than one that returns a near miss.

An unclosed or empty `[` is treated as a literal bracket rather than an error — refusing the
whole search over it would be a worse answer than matching what was plainly typed.

## Bounds

Searching walks through `IVirtualFileSystem` rather than the host, so it inherits the mount
table, the read caps, and the privacy guarantee for free — and works over any implementation,
including the journaling decorator. `MeraglimOptions` bounds it:

| Setting | Default | Why |
| --- | --- | --- |
| `MaxFilesScanned` | 20,000 | One call cannot walk a whole disk |
| `MaxResults` | 200 | One call cannot fill the transcript |
| `MaxDepth` | 24 | A pathological tree cannot run forever |
| `SkipDirectories` | `.git`, `node_modules`, `bin`, `obj`, `target`, `dist`, … | Where searches go to die |

A capped result is reported as truncated, and the tools say so in their output. A caller that
cannot tell a complete answer from a capped one will report the first two hundred matches as
though they were all of them.

## What is skipped, and what fails

- **Binary files** are skipped by `fs_grep`. A NUL byte is the cheap, reliable tell; grepping
  one produces pages of mojibake and never the answer anyone wanted.
- **Unreadable files** — over the read cap, locked, vanished mid-walk — are skipped. One of
  them is not a reason to fail a search across thousands.
- **A bad search root is an error**, not an empty result. Swallowed, a mistyped root reports
  "no matches" and the agent concludes the thing it was looking for does not exist.
- **Patterns are model-supplied**, so both the glob and the regex carry a two-second match
  timeout. A catastrophically backtracking expression becomes a failed search with an
  actionable message rather than a wedged agent.
