using Cherub.Core.Abstractions;
using Cherub.Core.Conversation;
using Cherub.Core.Tools;
using Cherub.Shomer;
using Cherub.Tools.Masoret;
using Cherub.Vfs;

namespace Cherub.Tools.Files;

/// <summary>
/// Anchored editing as <c>fs_edit</c>: change the part of a file that is wrong and leave the rest
/// untouched. The alternative — asking a model to reproduce a whole file to change one line — is
/// how files silently lose the parts the model did not think to repeat.
/// </summary>
public sealed class FileEditTool : ITool, IWarded
{
    public const string ToolName = "fs_edit";

    private const string Properties = """
        {
          "path": { "type": "string", "description": "Virtual path in '/mount/dir/file' form. The file must already exist; use fs_write to create one." },
          "siman": { "type": "string", "description": "The revision mark fs_read reported for this file. The edit is refused if the file has changed since." },
          "expect": { "type": "string", "description": "The exact text to replace, quoted from fs_read including whitespace. Must occur exactly once unless 'all' is true." },
          "replacement": { "type": "string", "description": "The text to put in its place. Empty deletes the matched text." },
          "all": { "type": "boolean", "description": "Replace every occurrence instead of failing when the text is not unique. Defaults to false." }
        }
        """;

    private readonly IVirtualFileSystem _files;

    public FileEditTool(IVirtualFileSystem files) =>
        _files = files ?? throw new ArgumentNullException(nameof(files));

    public ToolSchema Schema { get; } = ToolSchema.Create(
        ToolName,
        "Replace an exact piece of text in an existing file, leaving everything else byte for "
        + "byte as it was. Read the file first: the edit is refused unless you pass back the siman "
        + "fs_read reported, so an edit written against a stale copy fails instead of clobbering "
        + "newer work. Prefer this to fs_write for any change to a file that already exists.",
        Properties,
        "path",
        "siman",
        "expect",
        "replacement");

    public ShomerRequest? Describe(ToolInvocation invocation)
    {
        var edit = Read(invocation);
        return edit is null
            ? null
            : new ShomerRequest(ToolName, ToolRisk.Mutating, edit.Path, MasoretPreview.Of(edit));
    }

    public async Task<ToolOutcome> InvokeAsync(
        ToolInvocation invocation,
        CancellationToken cancellationToken = default)
    {
        var edit = Read(invocation);
        if (edit is null)
        {
            return ToolOutcome.Error(
                invocation.Id, "'path', 'siman', 'expect' and 'replacement' are all required.");
        }

        try
        {
            // Re-read rather than trusting anything cached from Describe: the siman is checked
            // against the bytes on disk at the moment of writing, which is the only check worth
            // having. It narrows the window to that gap, it does not lock the file.
            var content = await _files.ReadTextAsync(edit.Path, cancellationToken);
            var result = MasoretPatch.Apply(content, edit);
            await _files.WriteTextAsync(edit.Path, result.Content, cancellationToken);

            var plural = result.Replacements == 1 ? string.Empty : "s";
            return ToolOutcome.Ok(
                invocation.Id,
                $"Applied {result.Replacements} replacement{plural} to '{edit.Path}'. "
                + $"Its siman is now {result.Siman}.");
        }
        catch (MasoretException ex)
        {
            return ToolOutcome.Error(invocation.Id, ex.Message);
        }
        catch (VfsException ex)
        {
            return ToolOutcome.Error(invocation.Id, ex.Message);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Never surface ex.Message: it would carry the host path this layer exists to hide.
            return ToolOutcome.Error(invocation.Id, $"Could not edit '{edit.Path}'.");
        }
    }

    /// <summary>The edit an invocation asks for, or null when the arguments cannot form one.</summary>
    private static MasoretEdit? Read(ToolInvocation invocation)
    {
        var path = invocation.GetString("path");
        var siman = invocation.GetString("siman");
        var expect = invocation.GetString("expect");
        var replacement = invocation.GetString("replacement");

        if (string.IsNullOrWhiteSpace(path) || siman is null || string.IsNullOrEmpty(expect) || replacement is null)
        {
            return null;
        }

        return new MasoretEdit(path, siman, expect, replacement, IsTrue(invocation.GetString("all")));
    }

    private static bool IsTrue(string? value) =>
        bool.TryParse(value, out var parsed) && parsed;
}
