# Conversation history

Morat keeps each conversation on disk so you can leave and pick it up later. History lives
**per project**, under the project's own `.cherub/conversations/` — not a global home directory.
That is a deliberate, open-source-friendly choice: a coding session belongs to the project it
happened in, and there is nothing to hide about it.

## How it works

- The active conversation is **auto-saved after every turn**, so it is always resumable; you
  never have to remember to save.
- Each conversation is one JSON file named by a sortable, typable id (`yyyyMMdd-HHmmss-xx`).
  Files are indented and human-readable on purpose — they are meant to be inspected, diffed, and
  (if you like) committed.
- A file holds the id, created/updated timestamps, the provider and model, and the full
  transcript — enough to replay the conversation exactly.

## Commands

| Command | Does |
| --- | --- |
| `/list` | List saved conversations, newest first: id, last activity, message count, and the first prompt as a title. The current one is marked. |
| `/resume <id>` | Reopen a saved conversation and keep talking. A unique **prefix** of the id works, so `/resume 20260724` is usually enough. |
| `/reset` | Clear the transcript and start a **new** conversation. The one you were in stays saved and resumable. |

A failed save never sinks the turn you just had — history is a convenience, so a write error is
reported and the session continues.

## Design

`Cherub.Sessions` owns storage: `ConversationRecord` (the on-disk shape) and `ConversationStore`
(read/write/list/resolve over one directory, with atomic writes and traversal-safe ids). The
shell talks to it through the `IConversationStore` seam in `Cherub.Tui`, so the TUI never depends
on the storage layer — `Cherub.Cli` supplies the `FileConversationStore` adapter. This mirrors
how `/model` persistence works behind `IModelStore`.

## Privacy

The transcript is stored verbatim, including any file contents the agent read. Because file
access already goes through the [virtual filesystem](vfs.md), what is stored are **virtual**
paths (`/work/...`), never host paths — the same guarantee that holds in the live session holds
in the saved file. The directory is git-ignored by default (`.cherub/` is in `.gitignore`), so
history is not committed unless you choose to.
