using Cherub.Core.Abstractions;
using Cherub.Core.Conversation;
using Cherub.Core.Tools;
using Cherub.Shomer;
using Cherub.Tools.Masoret;
using Cherub.Vfs;

namespace Cherub.Tools.Files;

/// <summary>
/// Exposes <see cref="IVirtualFileSystem"/> writes to the model as <c>fs_write</c>. A whole-file
/// overwrite is the bluntest thing the agent can do to a file, so it describes itself to the
/// watchman and shows the operator what is about to land.
/// </summary>
public sealed class FileWriteTool : ITool, IWarded
{
    public const string ToolName = "fs_write";

    private const string Properties = """
        {
          "path": { "type": "string", "description": "Virtual path in '/mount/dir/file' form to write. Parent directories are created as needed." },
          "content": { "type": "string", "description": "The full text to write. Overwrites any existing file." }
        }
        """;

    private readonly IVirtualFileSystem _files;

    public FileWriteTool(IVirtualFileSystem files) =>
        _files = files ?? throw new ArgumentNullException(nameof(files));

    public ToolSchema Schema { get; } = ToolSchema.Create(
        ToolName,
        "Write a text file to the virtual filesystem, creating parent directories and overwriting "
        + "any existing file. Paths are virtual ('/mount/...'); the real location on disk is hidden.",
        Properties,
        "path",
        "content");

    public ShomerRequest? Describe(ToolInvocation invocation)
    {
        var path = invocation.GetString("path");
        var content = invocation.GetString("content");

        // Malformed arguments are not a consent question. Waving them through gets the operator
        // a better error from the tool below than the watchman could have written.
        return string.IsNullOrWhiteSpace(path) || content is null
            ? null
            : new ShomerRequest(ToolName, ToolRisk.Mutating, path, MasoretPreview.OfWrite(content));
    }

    public async Task<ToolOutcome> InvokeAsync(
        ToolInvocation invocation,
        CancellationToken cancellationToken = default)
    {
        var path = invocation.GetString("path");
        if (string.IsNullOrWhiteSpace(path))
        {
            return ToolOutcome.Error(invocation.Id, "The 'path' argument is required.");
        }

        var content = invocation.GetString("content");
        if (content is null)
        {
            return ToolOutcome.Error(invocation.Id, "The 'content' argument is required.");
        }

        try
        {
            await _files.WriteTextAsync(path, content, cancellationToken);
            return ToolOutcome.Ok(invocation.Id, $"Wrote {content.Length} characters to '{path}'.");
        }
        catch (VfsException ex)
        {
            return ToolOutcome.Error(invocation.Id, ex.Message);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Never surface ex.Message: it would carry the host path this layer exists to hide.
            return ToolOutcome.Error(invocation.Id, $"Could not write '{path}'.");
        }
    }
}
