using System.Text;
using System.Text.RegularExpressions;
using Cherub.Core.Abstractions;
using Cherub.Core.Conversation;
using Cherub.Core.Tools;
using Cherub.Vfs;

namespace Cherub.Tools.Files;

/// <summary>
/// Searching file contents as <c>fs_grep</c>. Read-only, and the cheapest way to answer "where is
/// this defined" without reading half the tree into the transcript.
/// </summary>
public sealed class FileGrepTool : ITool
{
    public const string ToolName = "fs_grep";

    private const string Properties = """
        {
          "pattern": { "type": "string", "description": "Regular expression matched against each line." },
          "files": { "type": "string", "description": "Optional glob limiting which files are searched, such as '*.cs'." },
          "path": { "type": "string", "description": "Virtual directory to search below. Defaults to '/', which covers every mount." },
          "ignoreCase": { "type": "boolean", "description": "Match without regard to case. Defaults to false." }
        }
        """;

    private readonly Meraglim _scouts;

    public FileGrepTool(Meraglim scouts) =>
        _scouts = scouts ?? throw new ArgumentNullException(nameof(scouts));

    public ToolSchema Schema { get; } = ToolSchema.Create(
        ToolName,
        "Search file contents for a regular expression and return matching lines as "
        + "'path:line: text'. Prefer this to reading files one by one when you are looking for "
        + "where something is used or defined. Binary files and build output are skipped.",
        Properties,
        "pattern");

    public async Task<ToolOutcome> InvokeAsync(
        ToolInvocation invocation,
        CancellationToken cancellationToken = default)
    {
        var pattern = invocation.GetString("pattern");
        if (string.IsNullOrWhiteSpace(pattern))
        {
            return ToolOutcome.Error(invocation.Id, "The 'pattern' argument is required.");
        }

        var files = invocation.GetString("files");
        var root = invocation.GetString("path");

        try
        {
            var found = await _scouts.GrepAsync(
                pattern,
                string.IsNullOrWhiteSpace(files) ? null : files,
                string.IsNullOrWhiteSpace(root) ? "/" : root,
                bool.TryParse(invocation.GetString("ignoreCase"), out var fold) && fold,
                cancellationToken);

            if (found.Items.Count == 0)
            {
                return ToolOutcome.Ok(
                    invocation.Id,
                    $"No matches for '{pattern}' in {found.FilesScanned} file(s) searched.");
            }

            var report = new StringBuilder();
            foreach (var hit in found.Items)
            {
                report.Append(hit.Path.Canonical).Append(':').Append(hit.Line).Append(": ").AppendLine(hit.Text);
            }

            if (found.Truncated)
            {
                report.Append($"(stopped at {found.Items.Count} matches — narrow the search for the rest)");
            }

            return ToolOutcome.Ok(invocation.Id, report.ToString().TrimEnd());
        }
        catch (VfsException ex)
        {
            return ToolOutcome.Error(invocation.Id, ex.Message);
        }
        catch (RegexMatchTimeoutException)
        {
            // A pattern that backtracks catastrophically. Say so plainly: left as a generic
            // failure, a model will retry the same expression until the turn budget is gone.
            return ToolOutcome.Error(
                invocation.Id,
                $"'{pattern}' took too long to match and was abandoned. Simplify it — nested "
                + "quantifiers such as '(a+)+' are the usual cause.");
        }
        catch (ArgumentException ex)
        {
            return ToolOutcome.Error(invocation.Id, $"'{pattern}' is not a usable expression: {ex.Message}");
        }
    }
}
