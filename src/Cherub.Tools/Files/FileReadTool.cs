using Cherub.Core.Abstractions;
using Cherub.Core.Conversation;
using Cherub.Core.Tools;
using Cherub.Vfs;

namespace Cherub.Tools.Files;

/// <summary>Exposes <see cref="IVirtualFileSystem"/> reads to the model as <c>fs_read</c>.</summary>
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
        + "guessing a file's contents.",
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
            return ToolOutcome.Ok(invocation.Id, await _files.ReadTextAsync(path, cancellationToken));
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
}
