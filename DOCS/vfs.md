# Virtual filesystem

`Cherub.Vfs` is a privacy layer over the real filesystem. When the agent reads or writes a
file, it works a **virtual path** — the real location on disk is never handed across. Everything
the model sees, including error text and directory listings, is expressed against a mount name,
so the host's directory structure (a username, a project path, a home directory) stays hidden.

It is a small project with no dependencies but the BCL, sitting behind the `fs_read`,
`fs_write`, and `fs_list` tools (see [tools.md](tools.md)).

## Virtual paths

A virtual path is always `/`-rooted, `/`-separated, and free of any host prefix:

```
/work/src/Foo.cs
└──┬─┘└────┬────┘
 mount   path within the mount
```

The first segment names a **mount**; the rest is the path inside it. `VirtualPath.Parse`
normalises `.`, `//`, and `..` and **refuses anything that would climb above the mount root** —
`/work/../secret` is rejected before any real path is built. A `\` is illegal in a virtual path
(it is a separator on NTFS), so one path means the same thing on every host.

## Mounts and NTFS / ext4 compatibility

A `VfsMount` binds a mount name to a real host directory and a `FileSystemKind` — `Ntfs` or
`Ext4`. That kind is the compatibility knob:

- **Separators.** Virtual paths are `/`-only; the mount joins segments with the host separator
  (`\` on NTFS, `/` on ext4), so the same virtual path resolves correctly on either.
- **Case.** NTFS folds case, ext4 does not. An `Ntfs` mount matches names case-insensitively; an
  `Ext4` mount case-sensitively. `VfsMount.ForCurrentOs` picks the kind from the running OS, but
  it can be set explicitly to emulate the other.

The virtual namespace is identical either way: a file at `C:\Users\me\proj\src\Foo.cs` on NTFS
and `/home/me/proj/src/Foo.cs` on ext4 are both `/work/src/Foo.cs` to the agent.

## The privacy boundary

The host path exists in exactly one place — `HostVirtualFileSystem`, which builds it for the IO
call and never returns it. Two directions are guarded:

- **Virtual → host** (`VfsMount.ToHostPath`) canonicalises the combined path and re-checks it is
  under the mount root, a backstop behind parse-time `..` handling that also catches rooted
  segments (a segment like `C:`) and separator quirks.
- **Host → virtual** (`VfsMount.ToVirtual`) strips the root prefix and re-emits `/mount/...`; a
  path outside the root is refused rather than shown. This is what keeps listings leak-free.

Errors follow the same rule. A missing file reports `'/work/nope.txt' is not a file.`, never the
disk path; the tools swallow `IOException`/`UnauthorizedAccessException` messages, which would
otherwise carry the real path, and replace them with a virtual-only message.

## Bounds

`VfsOptions` caps a single call: 1 MiB read, 1 MiB write, 1000 listing entries by default. A
read is refused on file size before the file is opened; a write is refused on byte count before
disk is touched.

## Wiring

The CLI mounts the current working directory as `work`:

```csharp
var files = new HostVirtualFileSystem(new VfsMountTable(
    VfsMount.ForCurrentOs("work", Directory.GetCurrentDirectory())));
```

`IVirtualFileSystem` is the seam the tools depend on, so a different backing store (an in-memory
tree, a remote store) drops in without touching them. More mounts can be added to the table; the
agent finds them with `fs_list` on `/`.

## Decorators

That seam is also what lets behaviour be layered without any tool knowing. `Kelim` stacks two:

```
DemutFileSystem     the working copy — writes stop here until /accept   (demut.md)
ZikaronFileSystem   journals what actually lands, for /undo             (shomer.md)
HostVirtualFileSystem                                                   the real project
```

Both are `IVirtualFileSystem` in and `IVirtualFileSystem` out, so `fs_read`, `fs_grep` and
everything else address one coherent tree and stay unaware of either. A tool added later gets
both behaviours for free — which is the point of putting them here rather than in the tools.

## Agent instructions

The model is told how to use the VFS through `VirtualFilesystemPrompt` (in `Cherub.Core.Prompts`),
which `RuntimeConfiguration.Agent` appends to the system prompt after the grounding policy. It
establishes that virtual paths are the only addressing scheme, that the host path is hidden on
purpose, and the workflow: `fs_list` on `/` to discover mounts, list a directory before assuming
its contents, `fs_read` rather than guessing a file, `fs_write` to create or overwrite. It also
tells the agent to read errors as "fix the path" signals and to refer to files by virtual path
when citing or editing them — tying the file tools back into the verify-or-decline habit.

## Known limitation

Containment is enforced with `Path.GetFullPath`, which resolves `..` and separators but **does
not resolve symlinks**. A symlink placed inside a mount root that targets a location outside it
would pass the check. Mount only directories you would let the agent read wholesale; symlink-
aware resolution is a candidate hardening if untrusted trees are ever mounted.
