using System.Text;
using Cherub.Core.Abstractions;
using Cherub.Core.Conversation;
using Cherub.Core.Tools;
using Cherub.Vfs;

namespace Cherub.Tools.Files;

/// <summary>Exposes <see cref="IVirtualFileSystem"/> listings to the model as <c>fs_list</c>.</summary>
public sealed class FileListTool : ITool
{
    public const string ToolName = "fs_list";

    private const string Properties = """
        {
          "path": { "type": "string", "description": "Virtual directory to list. Use '/' to list the available mounts. Defaults to '/'." }
        }
        """;

    private readonly IVirtualFileSystem _files;

    public FileListTool(IVirtualFileSystem files) =>
        _files = files ?? throw new ArgumentNullException(nameof(files));

    public ToolSchema Schema { get; } = ToolSchema.Create(
        ToolName,
        "List a directory in the virtual filesystem. Start at '/' to see the mounts you can reach, "
        + "then drill in. Paths returned are virtual ('/mount/...'); real disk locations are hidden.",
        Properties);

    public async Task<ToolOutcome> InvokeAsync(
        ToolInvocation invocation,
        CancellationToken cancellationToken = default)
    {
        var path = invocation.GetString("path");
        if (string.IsNullOrWhiteSpace(path))
        {
            path = "/";
        }

        try
        {
            var entries = await _files.ListAsync(path, cancellationToken);
            return ToolOutcome.Ok(invocation.Id, Render(path, entries));
        }
        catch (VfsException ex)
        {
            return ToolOutcome.Error(invocation.Id, ex.Message);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Never surface ex.Message: it would carry the host path this layer exists to hide.
            return ToolOutcome.Error(invocation.Id, $"Could not list '{path}'.");
        }
    }

    public static string Render(string path, IReadOnlyList<VfsEntry> entries)
    {
        if (entries.Count == 0)
        {
            return $"{path} is empty.";
        }

        var text = new StringBuilder();
        foreach (var entry in entries)
        {
            text.Append(entry.IsDirectory ? "[dir]  " : "[file] ").Append(entry.Path);
            if (!entry.IsDirectory)
            {
                text.Append(" (").Append(entry.Size).Append(" bytes)");
            }

            text.Append('\n');
        }

        return text.ToString().TrimEnd('\n');
    }
}
