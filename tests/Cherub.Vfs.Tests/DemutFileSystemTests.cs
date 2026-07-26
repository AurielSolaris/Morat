using Cherub.Vfs;

namespace Cherub.Vfs.Tests;

public class DemutFileSystemTests : IDisposable
{
    private readonly TempDirectory _dir = new();

    public void Dispose() => _dir.Dispose();

    private DemutFileSystem Copy() =>
        new(new HostVirtualFileSystem(new VfsMountTable(VfsMount.ForCurrentOs("work", _dir.Path))));

    private string RealText(string relative) => File.ReadAllText(Path.Combine(_dir.Path, relative));

    private bool RealExists(string relative) => File.Exists(Path.Combine(_dir.Path, relative));

    private static async Task<string[]> NamesAsync(DemutFileSystem files, string path) =>
        [.. (await files.ListAsync(path)).Select(e => e.Path.Canonical)];

    [Fact]
    public async Task Reads_fall_through_to_the_real_project()
    {
        _dir.Write("a.txt", "real");

        Assert.Equal("real", await Copy().ReadTextAsync("/work/a.txt"));
    }

    [Fact]
    public async Task A_write_is_visible_to_the_agent_immediately()
    {
        var files = Copy();

        await files.WriteTextAsync("/work/a.txt", "drafted");

        Assert.Equal("drafted", await files.ReadTextAsync("/work/a.txt"));
    }

    [Fact]
    public async Task A_write_does_not_touch_the_real_project()
    {
        _dir.Write("a.txt", "real");
        var files = Copy();

        await files.WriteTextAsync("/work/a.txt", "drafted");

        Assert.Equal("real", RealText("a.txt"));
    }

    [Fact]
    public async Task A_created_file_does_not_appear_on_disk()
    {
        var files = Copy();

        await files.WriteTextAsync("/work/new.txt", "hello");

        Assert.False(RealExists("new.txt"));
        Assert.True(await files.ExistsAsync("/work/new.txt"));
    }

    [Fact]
    public async Task A_staged_deletion_hides_the_file_without_removing_it()
    {
        _dir.Write("a.txt", "real");
        var files = Copy();

        await files.DeleteAsync("/work/a.txt");

        Assert.False(await files.ExistsAsync("/work/a.txt"));
        Assert.True(RealExists("a.txt"));
    }

    [Fact]
    public async Task Reading_a_staged_deletion_reports_it_as_gone()
    {
        _dir.Write("a.txt", "real");
        var files = Copy();
        await files.DeleteAsync("/work/a.txt");

        var ex = await Assert.ThrowsAsync<VfsException>(() => files.ReadTextAsync("/work/a.txt"));
        Assert.Contains("not a file", ex.Message);
    }

    [Fact]
    public async Task The_second_write_still_diffs_against_the_real_original()
    {
        _dir.Write("a.txt", "real");
        var files = Copy();

        await files.WriteTextAsync("/work/a.txt", "draft");
        await files.WriteTextAsync("/work/a.txt", "final");

        var entry = files.Stage.Find("/work/a.txt")!;
        Assert.Equal("real", entry.Original);
        Assert.Equal("final", entry.Staged);
    }

    [Fact]
    public async Task Writing_a_file_back_to_its_real_contents_leaves_nothing_staged()
    {
        _dir.Write("a.txt", "real");
        var files = Copy();

        await files.WriteTextAsync("/work/a.txt", "draft");
        await files.WriteTextAsync("/work/a.txt", "real");

        Assert.True(files.Stage.IsEmpty);
    }

    [Fact]
    public async Task A_listing_shows_a_staged_creation()
    {
        _dir.Write("a.txt", "real");
        var files = Copy();
        await files.WriteTextAsync("/work/new.txt", "hello");

        Assert.Equal(["/work/a.txt", "/work/new.txt"], await NamesAsync(files, "/work"));
    }

    [Fact]
    public async Task A_listing_hides_a_staged_deletion()
    {
        _dir.Write("a.txt", "real");
        _dir.Write("b.txt", "real");
        var files = Copy();
        await files.DeleteAsync("/work/a.txt");

        Assert.Equal(["/work/b.txt"], await NamesAsync(files, "/work"));
    }

    [Fact]
    public async Task A_listing_shows_a_modified_file_once_with_its_staged_size()
    {
        _dir.Write("a.txt", "real");
        var files = Copy();
        await files.WriteTextAsync("/work/a.txt", "much longer contents");

        var entry = Assert.Single(await files.ListAsync("/work"));
        Assert.Equal("/work/a.txt", entry.Path.Canonical);
        Assert.Equal("much longer contents".Length, entry.Size);
    }

    [Fact]
    public async Task A_directory_that_exists_only_in_the_working_copy_is_listed()
    {
        _dir.Write("a.txt", "real");
        var files = Copy();
        await files.WriteTextAsync("/work/fresh/deep.txt", "hello");

        var entries = await files.ListAsync("/work");

        Assert.Contains(entries, e => e.Path.Canonical == "/work/fresh" && e.IsDirectory);
    }

    [Fact]
    public async Task A_directory_that_exists_only_in_the_working_copy_can_be_listed_into()
    {
        var files = Copy();
        await files.WriteTextAsync("/work/fresh/deep.txt", "hello");

        Assert.Equal(["/work/fresh/deep.txt"], await NamesAsync(files, "/work/fresh"));
    }

    [Fact]
    public async Task Listing_a_directory_that_exists_nowhere_still_fails()
    {
        var files = Copy();

        await Assert.ThrowsAsync<VfsException>(() => files.ListAsync("/work/nope"));
    }

    [Fact]
    public async Task A_real_directory_is_not_duplicated_by_a_staged_file_inside_it()
    {
        Directory.CreateDirectory(Path.Combine(_dir.Path, "src"));
        _dir.Write("src/a.txt", "real");
        var files = Copy();
        await files.WriteTextAsync("/work/src/b.txt", "hello");

        var entries = await files.ListAsync("/work");

        Assert.Single(entries, e => e.Path.Canonical == "/work/src");
    }

    [Fact]
    public async Task Listing_the_root_still_enumerates_mounts()
    {
        var files = Copy();
        await files.WriteTextAsync("/work/new.txt", "hello");

        Assert.Equal(["/work"], await NamesAsync(files, "/"));
    }

    [Fact]
    public async Task Deleting_a_file_that_is_not_there_stages_nothing()
    {
        var files = Copy();

        await files.DeleteAsync("/work/never.txt");

        Assert.True(files.Stage.IsEmpty);
    }

    [Fact]
    public async Task Paths_are_canonicalised_so_one_file_is_one_change()
    {
        var files = Copy();

        await files.WriteTextAsync("/work/./sub/../a.txt", "one");
        await files.WriteTextAsync("/work/a.txt", "two");

        Assert.Equal(1, files.Stage.Count);
    }

    [Fact]
    public async Task A_file_too_large_to_snapshot_is_staged_as_unacceptable()
    {
        _dir.Write("big.txt", new string('x', 500));
        var project = new HostVirtualFileSystem(
            new VfsMountTable(VfsMount.ForCurrentOs("work", _dir.Path)),
            new VfsOptions { MaxReadBytes = 64 });
        var files = new DemutFileSystem(project);

        await files.WriteTextAsync("/work/big.txt", "small");

        // We cannot show what accepting would destroy, so accepting must not be possible.
        var entry = files.Stage.Find("/work/big.txt")!;
        Assert.True(entry.Existed);
        Assert.Null(entry.Original);
        Assert.False(entry.StillMatches(new string('x', 500)));
    }

    [Fact]
    public void Accepts_a_shared_stage_so_the_pending_set_can_be_inspected()
    {
        var stage = new DemutStage();

        Assert.Same(stage, new DemutFileSystem(new MemoryFileSystem(), stage).Stage);
    }
}
