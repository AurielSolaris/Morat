# Masoret — anchored editing

*Hebrew מסורת, the scribal tradition. The Masoretes kept scripture from drifting by counting
it — letters, words, verses — so that a copyist's slip could be found rather than inherited.
This is the same trick with SHA-256.*

## The problem

Ask a model to change one line of a file and the usual mechanism is: read the file, produce
the whole file again with the line changed, write it back. What actually arrives is the whole
file *as the model remembers it* — minus the comment it thought was noise, the import it did
not think to repeat, and the section it summarised as `// ... rest unchanged`. The failure is
silent, and it lands on files nobody re-read.

`fs_edit` replaces an exact piece of a file and leaves everything else byte for byte.

## Siman — the revision mark

Every `fs_read` ends with a line the file itself does not contain:

```
-- /work/src/Agent.cs · siman 4f2a91c0 · pass this siman to fs_edit --
```

`Siman.Of(content)` is the first eight hex characters of the SHA-256 of the file. `fs_edit`
demands it back and refuses if it no longer matches, which catches the case the whole
mechanism exists for: **the file changed between the agent's read and its write.** A blank
siman never matches — "I didn't look" must not pass for "I read it".

Eight characters is a staleness check, not a security boundary. It is enough to catch a file
that moved underneath the agent and short enough that a model quotes it back reliably.

This is the same idea as `.cherub/env.cfg` carrying a hash of the `config.cfg` it was built
from. Both answer "is this still the thing I derived from?" the same way.

## Three ways an edit is refused

| Refusal | What it means | What the agent should do |
| --- | --- | --- |
| Stale siman | The file changed since it was read | Read it again and re-anchor |
| Anchor absent | It is editing text it imagined | Quote `expect` exactly from `fs_read` |
| Anchor ambiguous | It does not know which one it means | Add surrounding lines, or pass `all` |

Every message is written for the model to act on, because the agent is the only reader who can
fix it. The siman is checked *before* the anchor: otherwise a stale file reports "anchor not
found" and the agent invents different anchors until one sticks.

## Line endings

An anchor quoted with `\n` against a CRLF file would never match, and that is a mismatch about
nothing. The literal search runs first; only if it misses, and only if the file contains CRLF,
are the anchor and replacement re-expressed in CRLF and tried again. A file that genuinely
mixes endings is still matched exactly first.

## Arguments

| Argument | Required | Meaning |
| --- | --- | --- |
| `path` | yes | Virtual path. The file must exist — `fs_write` creates. |
| `siman` | yes | The mark from the most recent `fs_read` of this file. |
| `expect` | yes | Exact text to replace. Unique unless `all`. |
| `replacement` | yes | What takes its place. Empty deletes. |
| `all` | no | Replace every occurrence instead of refusing an ambiguous anchor. |

A successful edit reports the file's **new** siman, so a second edit to the same file needs no
second read.

## Modules

`MasoretPatch` is pure — no IO, no paths — so the rules about what makes an edit safe are
testable on their own. `FileEditTool` is the thin layer that reads, applies, and writes.
`MasoretPreview` renders the change as the handful of `-`/`+` lines the watchman shows you: it
is deliberately not a full diff, because a screen of context is how consent prompts come to be
approved unread.

See [shomer.md](shomer.md) for the consent step and [vfs.md](vfs.md) for the addressing.
