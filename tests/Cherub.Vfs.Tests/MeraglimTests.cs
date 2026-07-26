using Cherub.Vfs;

namespace Cherub.Vfs.Tests;

public class MeraglimTests : IDisposable
{
    private readonly TempDirectory _dir = new();

    public void Dispose() => _dir.Dispose();

    private Meraglim Scouts(MeraglimOptions? options = null) =>
        new(new HostVirtualFileSystem(new VfsMountTable(VfsMount.ForCurrentOs("work", _dir.Path))), options);

    private static string[] Paths<T>(MeraglimResult<VirtualPath> result) =>
        [.. result.Items.Select(p => p.Canonical).Order(StringComparer.Ordinal)];

    [Fact]
    public async Task Finds_files_by_extension_at_any_depth()
    {
        _dir.Write("Program.cs", "x");
        _dir.Write("src/deep/Other.cs", "x");
        _dir.Write("readme.md", "x");

        var result = await Scouts().GlobAsync("*.cs");

        Assert.Equal(["/work/Program.cs", "/work/src/deep/Other.cs"], Paths<VirtualPath>(result));
    }

    [Fact]
    public async Task Reports_virtual_paths_and_never_the_host_root()
    {
        _dir.Write("a.txt", "x");

        var result = await Scouts().GlobAsync("*.txt");

        Assert.DoesNotContain(result.Items, p => p.Canonical.Contains(_dir.Path, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Searches_below_a_given_root_only()
    {
        _dir.Write("top.cs", "x");
        _dir.Write("src/inner.cs", "x");

        var result = await Scouts().GlobAsync("*.cs", root: "/work/src");

        Assert.Equal(["/work/src/inner.cs"], Paths<VirtualPath>(result));
    }

    [Fact]
    public async Task Skips_the_directories_searches_go_to_die_in()
    {
        _dir.Write("keep.cs", "x");
        _dir.Write("node_modules/pkg/index.cs", "x");
        _dir.Write("obj/generated.cs", "x");

        var result = await Scouts().GlobAsync("*.cs");

        Assert.Equal(["/work/keep.cs"], Paths<VirtualPath>(result));
    }

    [Fact]
    public async Task Searches_a_skipped_directory_when_the_set_is_replaced()
    {
        _dir.Write("node_modules/pkg/index.cs", "x");

        var result = await Scouts(new MeraglimOptions { SkipDirectories = new HashSet<string>() })
            .GlobAsync("*.cs");

        Assert.Single(result.Items);
    }

    [Fact]
    public async Task Reports_a_complete_search_as_untruncated()
    {
        _dir.Write("a.cs", "x");

        Assert.False((await Scouts().GlobAsync("*.cs")).Truncated);
    }

    [Fact]
    public async Task Reports_truncation_when_the_result_cap_is_hit()
    {
        for (var i = 0; i < 5; i++)
        {
            _dir.Write($"file{i}.cs", "x");
        }

        var result = await Scouts(new MeraglimOptions { MaxResults = 2 }).GlobAsync("*.cs");

        Assert.Equal(2, result.Items.Count);
        Assert.True(result.Truncated);
    }

    [Fact]
    public async Task Stops_descending_past_the_depth_cap()
    {
        _dir.Write("a/b/c/deep.cs", "x");

        var result = await Scouts(new MeraglimOptions { MaxDepth = 2 }).GlobAsync("*.cs");

        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task Finds_matching_lines_with_their_numbers()
    {
        _dir.Write("a.txt", "alpha\nbeta\ngamma\n");

        var result = await Scouts().GrepAsync("beta");

        var hit = Assert.Single(result.Items);
        Assert.Equal(2, hit.Line);
        Assert.Equal("beta", hit.Text);
        Assert.Equal("/work/a.txt", hit.Path.Canonical);
    }

    [Fact]
    public async Task Grep_takes_a_regex_rather_than_a_literal()
    {
        _dir.Write("a.txt", "value = 42\n");

        var result = await Scouts().GrepAsync(@"value\s*=\s*\d+");

        Assert.Single(result.Items);
    }

    [Fact]
    public async Task Grep_is_case_sensitive_by_default()
    {
        _dir.Write("a.txt", "Beta\n");

        Assert.Empty((await Scouts().GrepAsync("beta")).Items);
    }

    [Fact]
    public async Task Grep_ignores_case_when_asked_to()
    {
        _dir.Write("a.txt", "Beta\n");

        Assert.Single((await Scouts().GrepAsync("beta", ignoreCase: true)).Items);
    }

    [Fact]
    public async Task Grep_can_be_restricted_to_files_matching_a_glob()
    {
        _dir.Write("a.cs", "needle\n");
        _dir.Write("b.md", "needle\n");

        var result = await Scouts().GrepAsync("needle", files: "*.cs");

        Assert.Equal("/work/a.cs", Assert.Single(result.Items).Path.Canonical);
    }

    [Fact]
    public async Task Grep_skips_binary_files()
    {
        _dir.Write("a.bin", "needle\0needle\n");
        _dir.Write("b.txt", "needle\n");

        var result = await Scouts().GrepAsync("needle");

        Assert.Equal("/work/b.txt", Assert.Single(result.Items).Path.Canonical);
    }

    [Fact]
    public async Task Grep_skips_a_file_it_cannot_read_rather_than_failing()
    {
        _dir.Write("big.txt", new string('x', 200) + "\nneedle\n");
        _dir.Write("small.txt", "needle\n");

        var files = new HostVirtualFileSystem(
            new VfsMountTable(VfsMount.ForCurrentOs("work", _dir.Path)),
            new VfsOptions { MaxReadBytes = 64 });

        var result = await new Meraglim(files).GrepAsync("needle");

        Assert.Equal("/work/small.txt", Assert.Single(result.Items).Path.Canonical);
    }

    [Fact]
    public async Task Grep_truncates_a_very_long_matching_line()
    {
        _dir.Write("a.txt", new string('n', Meraglim.MaxLineLength + 50));

        var hit = Assert.Single((await Scouts().GrepAsync("nnn")).Items);

        Assert.Equal(Meraglim.MaxLineLength + 1, hit.Text.Length);
        Assert.EndsWith("…", hit.Text);
    }

    [Fact]
    public async Task Grep_reports_truncation_at_the_result_cap()
    {
        _dir.Write("a.txt", string.Join('\n', Enumerable.Repeat("needle", 10)));

        var result = await Scouts(new MeraglimOptions { MaxResults = 3 }).GrepAsync("needle");

        Assert.Equal(3, result.Items.Count);
        Assert.True(result.Truncated);
    }

    [Fact]
    public async Task Refuses_a_search_root_that_is_not_a_path()
    {
        // Swallowed, a mistyped root reports "no matches" and the agent concludes the thing it
        // was looking for does not exist.
        await Assert.ThrowsAsync<VfsException>(() => Scouts().GlobAsync("*.cs", root: "no-slash"));
    }

    [Fact]
    public async Task Keeps_searching_past_a_directory_it_cannot_list()
    {
        _dir.Write("a.cs", "x");

        var result = await Scouts().GlobAsync("*.cs", root: "/work");

        Assert.Single(result.Items);
    }

    [Fact]
    public async Task Grep_rejects_a_blank_pattern()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => Scouts().GrepAsync("  "));
    }

    [Fact]
    public async Task Walking_the_root_covers_every_mount()
    {
        using var second = new TempDirectory();
        _dir.Write("a.cs", "x");
        second.Write("b.cs", "x");

        var files = new HostVirtualFileSystem(new VfsMountTable(
            VfsMount.ForCurrentOs("work", _dir.Path),
            VfsMount.ForCurrentOs("docs", second.Path)));

        var result = await new Meraglim(files).GlobAsync("*.cs");

        Assert.Equal(["/docs/b.cs", "/work/a.cs"], Paths<VirtualPath>(result));
    }
}
