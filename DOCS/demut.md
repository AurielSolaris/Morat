# Demut — the working copy

*Hebrew דמות, likeness — Genesis 1:26, "in our image, after our likeness". A likeness of the
project that the agent works in, so the project itself is never touched by accident.*

The agent reads and writes through a likeness of your project. Its changes are visible to it
immediately — reads, searches and further edits all see them — but nothing reaches your files
until you have read the diff and said yes.

```
                 ┌──────────────────────────────┐
   the agent ──▶ │ Demut      the working copy  │  writes stop here
                 ├──────────────────────────────┤
                 │ Zikaron    the change journal│  /undo, after acceptance
                 ├──────────────────────────────┤
                 │ Host       your project      │  only /accept writes here
                 └──────────────────────────────┘
```

| Command | Does |
| --- | --- |
| `/diff [path]` | Show what the agent changed, as a unified diff |
| `/accept [path]` | Push it to the project — all of it, or one file |
| `/reject [path]` | Discard it. The project was never touched |

A turn that leaves changes staged says so unprompted, because otherwise the agent reports
editing a file, nothing appears on disk, and the review step reads as a bug.

## Why an overlay and not a copy

This is the same trick as a virtual DOM, and it is a trick for the same reason: **a virtual DOM
is not a copy of the document.** It is a light structure that reconciles against the real one.

Copying the project up front would cost the whole tree at every startup, and — worse — the copy
would go stale the moment you edited a file in your own editor. Accepting would then write the
agent's memory of the file over your work, silently. Reading through to the real tree instead
means the two stay in step, and keeping the original of each file the agent touched is what
makes both the diff and the conflict check possible.

So `Demut` stages only what the agent wrote:

- **Reads** fall through to the real project, unless that path is staged.
- **Writes and deletes** go to the stage and nowhere else.
- **Listings** merge the two: staged creations appear, staged deletions disappear, and a
  directory that exists only in the working copy is listed like any other.

Everything above it — the file tools, `fs_grep`, `fs_glob` — is unchanged and unaware. They
address one coherent filesystem, which is exactly what `IVirtualFileSystem` is for.

## Reconciliation

Accepting is not a blind replay. For each staged file, the real file is re-read and compared
against what was there when the agent first touched it:

| Staged | Real file now | Result |
| --- | --- | --- |
| modify | unchanged since staging | applied |
| modify | changed by someone else | **conflict** — left staged, nothing written |
| create | still absent | applied |
| create | something created it first | **conflict** |
| delete | unchanged since staging | applied |
| delete | changed by someone else | **conflict** |

A conflict is reported by path and the change stays staged, so you can `/diff` it against what
the file now says and decide. Files are applied one at a time, so one conflict never stops the
rest — the point is to keep what already succeeded.

A file too large to have been snapshotted (over `VfsOptions.MaxReadBytes`) is staged and
reviewable, but never acceptable: we cannot show you what accepting would destroy, so we will
not destroy it.

## What this changes about consent

With a working copy in play, `fs_write` and `fs_edit` are **not** individually gated by the
[watchman](shomer.md). Staging a change harms nothing, and the accept step is consent at a
better granularity — a change set read as a diff tells you more than a stream of per-write
approvals, and approving twenty prompts in a row is how people stop reading them.

Turn staging off and per-write consent comes back:

```jsonc
"workspace": { "staged": false }
```

`shell_run` stays gated either way. It cannot be staged.

## The honest limitation

**Commands run against the real project, not the working copy.** A `dotnet build` will not see
a staged edit. The consent prompt for `shell_run` warns you when changes are pending, and the
agent is told the same thing in its system prompt — but the limitation is real, and it is the
price of not copying the tree.

Materialising the working copy to a temp directory would fix it, and would reintroduce every
cost the overlay exists to avoid (and would not help anyway unless build inputs like
`node_modules` were copied too). If a project needs build-against-staged, that is the trade to
weigh deliberately, not a default to assume.

## Diffs

`Havdalah` (הבדלה, *separation* — the verb used when the light was divided from the darkness)
produces the hunks. It trims the common prefix and suffix first, so a one-line change in a
twenty-thousand-line file is compared as a one-line change; only the region that actually
differs gets the quadratic comparison, and past `MaxCompared` lines it degrades to "this block
became that block" rather than running forever.

## Undo still works afterwards

The journal sits *below* the working copy, so an accepted change is recorded as it lands and
`/undo` takes it back exactly as before — see [shomer.md](shomer.md). Before acceptance,
`/reject` is the undo, and it is cheaper: nothing was ever written.
