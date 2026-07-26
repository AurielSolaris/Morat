using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace Cherub.Vfs;

/// <summary>
/// The scouts (Hebrew <i>meraglim</i>, those sent to search out the land — Numbers 13): finds
/// files by name and text by pattern, and reports back in virtual paths only.
///
/// It walks through <see cref="IVirtualFileSystem"/> rather than the host directly, so it inherits
/// the mount table, the read caps, and the privacy guarantee for free, and works over any
/// implementation — including the journaling decorator.
/// </summary>
public sealed class Meraglim
{
    /// <summary>Characters of a matching line kept. A minified bundle is one very long line.</summary>
    public const int MaxLineLength = 300;

    private readonly IVirtualFileSystem _files;
    private readonly MeraglimOptions _options;

    public Meraglim(IVirtualFileSystem files, MeraglimOptions? options = null)
    {
        _files = files ?? throw new ArgumentNullException(nameof(files));
        _options = options ?? MeraglimOptions.Default;
    }

    /// <summary>Files whose virtual path matches a glob.</summary>
    public async Task<MeraglimResult<VirtualPath>> GlobAsync(
        string pattern,
        string root = "/",
        CancellationToken cancellationToken = default)
    {
        var tavnit = new Tavnit(pattern);
        var found = new List<VirtualPath>();
        var scanned = 0;
        var truncated = false;

        await foreach (var path in WalkAsync(root, cancellationToken))
        {
            scanned++;
            if (!tavnit.Matches(path))
            {
                continue;
            }

            if (found.Count == _options.MaxResults)
            {
                truncated = true;
                break;
            }

            found.Add(path);
        }

        return new MeraglimResult<VirtualPath>(found, truncated || scanned >= _options.MaxFilesScanned, scanned);
    }

    /// <summary>Lines matching a regex, optionally restricted to files matching a glob.</summary>
    public async Task<MeraglimResult<MeraglimHit>> GrepAsync(
        string pattern,
        string? files = null,
        string root = "/",
        bool ignoreCase = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pattern);

        // The pattern comes from the model. A two-second cap turns a catastrophically
        // backtracking regex into a failed search rather than a wedged agent.
        var regex = new Regex(
            pattern,
            (ignoreCase ? RegexOptions.IgnoreCase : RegexOptions.None) | RegexOptions.CultureInvariant,
            TimeSpan.FromSeconds(2));

        var tavnit = files is null ? null : new Tavnit(files);
        var hits = new List<MeraglimHit>();
        var scanned = 0;
        var truncated = false;

        await foreach (var path in WalkAsync(root, cancellationToken))
        {
            if (tavnit is not null && !tavnit.Matches(path))
            {
                continue;
            }

            scanned++;
            var content = await TextOrNullAsync(path, cancellationToken);
            if (content is null)
            {
                continue;
            }

            if (Collect(regex, path, content, hits))
            {
                truncated = true;
                break;
            }
        }

        return new MeraglimResult<MeraglimHit>(hits, truncated || scanned >= _options.MaxFilesScanned, scanned);
    }

    /// <summary>Adds every match in one file. True when the result cap was reached.</summary>
    private bool Collect(Regex regex, VirtualPath path, string content, List<MeraglimHit> hits)
    {
        var lines = content.ReplaceLineEndings("\n").Split('\n');

        for (var i = 0; i < lines.Length; i++)
        {
            if (!regex.IsMatch(lines[i]))
            {
                continue;
            }

            if (hits.Count == _options.MaxResults)
            {
                return true;
            }

            var text = lines[i];
            hits.Add(new MeraglimHit(
                path, i + 1, text.Length <= MaxLineLength ? text : string.Concat(text.AsSpan(0, MaxLineLength), "…")));
        }

        return false;
    }

    /// <summary>The file as text, or null when it is unreadable, oversized, or not text at all.</summary>
    private async Task<string?> TextOrNullAsync(VirtualPath path, CancellationToken cancellationToken)
    {
        string content;

        try
        {
            content = await _files.ReadTextAsync(path.Canonical, cancellationToken);
        }
        catch (VfsException)
        {
            // Over the read cap, locked, or vanished mid-walk. One unreadable file is not a
            // reason to fail a search across thousands.
            return null;
        }

        // A NUL byte is the cheap, reliable tell for a binary file. Grepping one produces pages
        // of mojibake and never the answer anyone wanted.
        return content.Contains('\0', StringComparison.Ordinal) ? null : content;
    }

    /// <summary>Every file at or below <paramref name="root"/>, breadth first, within the caps.</summary>
    private async IAsyncEnumerable<VirtualPath> WalkAsync(
        string root,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var queue = new Queue<(string Path, int Depth)>();
        queue.Enqueue((string.IsNullOrWhiteSpace(root) ? "/" : root, 0));
        var seen = 0;
        var atRoot = true;

        while (queue.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (path, depth) = queue.Dequeue();

            IReadOnlyList<VfsEntry> entries;
            try
            {
                entries = await _files.ListAsync(path, cancellationToken);
            }
            catch (VfsException) when (!atRoot)
            {
                // A directory below the root that is unreadable or vanished mid-walk. One of
                // those is not a reason to fail a search across thousands of others — but a bad
                // *root* is, or a mistyped path silently reports "no matches" and the agent
                // concludes the thing it was looking for does not exist.
                continue;
            }

            atRoot = false;

            foreach (var entry in entries)
            {
                if (!entry.IsDirectory)
                {
                    yield return entry.Path;

                    if (++seen >= _options.MaxFilesScanned)
                    {
                        yield break;
                    }

                    continue;
                }

                if (depth + 1 < _options.MaxDepth && !_options.SkipDirectories.Contains(NameOf(entry.Path)))
                {
                    queue.Enqueue((entry.Path.Canonical, depth + 1));
                }
            }
        }
    }

    /// <summary>The last segment of a path — for a mount root, the mount's own name.</summary>
    private static string NameOf(VirtualPath path) =>
        path.Segments.Count == 0 ? path.MountName : path.Segments[^1];
}
