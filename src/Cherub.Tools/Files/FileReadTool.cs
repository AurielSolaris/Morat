using Cherub.Core.Abstractions;
using Cherub.Core.Conversation;
using Cherub.Core.Tools;
using Cherub.Tools.Masoret;
using Cherub.Vfs;

namespace Cherub.Tools.Files;

/// <summary>
/// Exposes <see cref="IVirtualFileSystem"/> reads to the model as <c>fs_read</c>. Every read
/// ends with the file's <see cref="Siman"/>, which <c>fs_edit</c> then demands back — that
/// hand-off is what makes an edit provably anchored to a version the agent actually saw.
/// </summary>
public sealed class FileReadTool : ITool
{
    public const string ToolName = "fs_read";

    private const string Properties = """
        {
          "path": { "type": "string", "description": "Virtual path in '/mount/dir/file' form, always '/'-separated. List '/' with fs_list to discover mount names." }
        }
        """;

    private readonly IVirtualFileSystem _files;

    public FileReadTool(IVirtualFileSystem files) =>
        _files = files ?? throw new ArgumentNullException(nameof(files));

    public ToolSchema Schema { get; } = ToolSchema.Create(
        ToolName,
        "Read a text file from the virtual filesystem and return its contents. Paths are virtual "
        + "('/mount/...'); the real location on disk is deliberately hidden. Use this instead of "
        + "guessing a file's contents. The last line reports the file's siman (revision mark), "
        + "which fs_edit requires — it is not part of the file.",
        Properties,
        "path");

    public async Task<ToolOutcome> InvokeAsync(
        ToolInvocation invocation,
        CancellationToken cancellationToken = default)
    {
        var path = invocation.GetString("path");
        if (string.IsNullOrWhiteSpace(path))
        {
            return ToolOutcome.Error(invocation.Id, "The 'path' argument is required.");
        }

        try
        {
            var content = await _files.ReadTextAsync(path, cancellationToken);
            return ToolOutcome.Ok(invocation.Id, WithSiman(path, content));
        }
        catch (VfsException ex)
        {
            return ToolOutcome.Error(invocation.Id, ex.Message);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Never surface ex.Message here: it would carry the host path this layer exists to hide.
            return ToolOutcome.Error(invocation.Id, $"Could not read '{path}'.");
        }
    }

    // The mark is computed over the file alone and appended after it, so quoting it back is
    // cheap and the footer can never be mistaken for a line the file actually contains.
    private static string WithSiman(string path, string content) =>
        $"{content}\n\n-- {path} · siman {Siman.Of(content)} · pass this siman to fs_edit --";
}
