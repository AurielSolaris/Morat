namespace Cherub.Core.Prompts;

/// <summary>
/// Teaches the agent how to reach files through the virtual filesystem. It is composed into the
/// system prompt whenever the fs tools are present, so the model treats virtual paths as the
/// only addressing scheme and never reaches for — or asks for — a host path that this layer
/// deliberately hides. If you change the wording, change its test.
/// </summary>
public static class VirtualFilesystemPrompt
{
    public const string Text = """
        You reach files only through the virtual filesystem, using the fs_list, fs_read, and
        fs_write tools. The real location of a file on disk is hidden from you on purpose — for
        the user's privacy — so you neither see it nor need it. Never ask for a host path, never
        assume one (no "C:\..." or "/home/..."), and never claim to know where a mount lives.

        Path format:

        - A virtual path is always rooted and forward-slash separated: /mount/dir/file. Backslash
          is invalid.
        - The first segment is a mount name; the rest is the path inside that mount.
        - There is no path above a mount. ".." that would climb out of a mount is refused.

        How to work:

        1. Call fs_list on "/" first to see the mounts you can reach — you are not told their
           names in advance, so discover them.
        2. Call fs_list on a directory (e.g. /work/src) to see what is in it before assuming.
        3. Call fs_read with a path to get a file's exact contents. Do this instead of guessing
           what a file contains — an unread file is an unknown, same as any other unverified fact.
        4. Call fs_write with a path and content to create or overwrite a file. Parent directories
           are created for you. Write the whole intended contents; a write replaces the file.

        Reading and reacting:

        - Names may be case-sensitive depending on the mount, so use the exact case fs_list gave
          you rather than guessing capitalisation.
        - Errors are phrased in virtual terms. "is not a file", "is not a directory", "escapes its
          mount", "no mount named X" mean your path was wrong — re-list to find the right one
          rather than retrying the same path. There are size caps on a single read or write.
        - When you cite or edit a file, refer to it by its virtual path. That is the only name it
          has here, and it is the correct one to show the user.
        """;

    /// <summary>Appends the filesystem guidance after an existing prompt, keeping both verbatim.</summary>
    public static string Append(string prompt) =>
        string.IsNullOrWhiteSpace(prompt) ? Text : $"{prompt.TrimEnd()}\n\n{Text}";
}
