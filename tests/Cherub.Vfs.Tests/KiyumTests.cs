using Cherub.Vfs;

namespace Cherub.Vfs.Tests;

public class KiyumTests : IDisposable
{
    private readonly TempDirectory _dir = new();

    public void Dispose() => _dir.Dispose();

    private DemutFileSystem Copy() =>
        new(new HostVirtualFileSystem(new VfsMountTable(VfsMount.ForCurrentOs("work", _dir.Path))));

    private string RealText(string relative) => File.ReadAllText(Path.Combine(_dir.Path, relative));

    private bool RealExists(string relative) => File.Exists(Path.Combine(_dir.Path, relative));

    [Fact]
    public void Nothing_staged_reviews_as_nothing()
    {
        Assert.Equal(string.Empty, Kiyum.Review(Copy()));
    }

    [Fact]
    public async Task A_modification_reviews_as_a_diff()
    {
        _dir.Write("a.txt", "one\ntwo\nthree");
        var files = Copy();
        await files.WriteTextAsync("/work/a.txt", "one\nTWO\nthree");

        var review = Kiyum.Review(files);

        Assert.Contains("modify /work/a.txt", review);
        Assert.Contains("-two", review);
        Assert.Contains("+TWO", review);
    }

    [Fact]
    public async Task A_review_counts_the_lines_changed()
    {
        _dir.Write("a.txt", "one\ntwo");
        var files = Copy();
        await files.WriteTextAsync("/work/a.txt", "one\nTWO");

        Assert.Contains("(+1 -1)", Kiyum.Review(files));
    }

    [Fact]
    public async Task A_creation_reviews_as_all_additions()
    {
        var files = Copy();
        await files.WriteTextAsync("/work/new.txt", "hello\nthere");

        var review = Kiyum.Review(files);

        Assert.Contains("create /work/new.txt", review);
        Assert.Contains("(+2 -0)", review);
    }

    [Fact]
    public async Task A_deletion_reviews_as_all_removals()
    {
        _dir.Write("a.txt", "one\ntwo");
        var files = Copy();
        await files.DeleteAsync("/work/a.txt");

        var review = Kiyum.Review(files);

        Assert.Contains("delete /work/a.txt", review);
        Assert.Contains("(+0 -2)", review);
    }

    [Fact]
    public async Task A_review_can_be_narrowed_to_one_file()
    {
        var files = Copy();
        await files.WriteTextAsync("/work/a.txt", "a");
        await files.WriteTextAsync("/work/b.txt", "b");

        var review = Kiyum.Review(files, "/work/a.txt");

        Assert.Contains("/work/a.txt", review);
        Assert.DoesNotContain("/work/b.txt", review);
    }

    [Fact]
    public async Task A_file_too_large_to_snapshot_says_why_it_cannot_be_accepted()
    {
        _dir.Write("big.txt", new string('x', 500));
        var files = new DemutFileSystem(new HostVirtualFileSystem(
            new VfsMountTable(VfsMount.ForCurrentOs("work", _dir.Path)),
            new VfsOptions { MaxReadBytes = 64 }));
        await files.WriteTextAsync("/work/big.txt", "small");

        Assert.Contains("too large to read", Kiyum.Review(files));
    }

    [Fact]
    public async Task Accepting_writes_the_change_to_the_real_project()
    {
        _dir.Write("a.txt", "real");
        var files = Copy();
        await files.WriteTextAsync("/work/a.txt", "accepted");

        await Kiyum.ApplyAsync(files);

        Assert.Equal("accepted", RealText("a.txt"));
    }

    [Fact]
    public async Task Accepting_creates_a_new_file_on_disk()
    {
        var files = Copy();
        await files.WriteTextAsync("/work/new.txt", "hello");

        await Kiyum.ApplyAsync(files);

        Assert.Equal("hello", RealText("new.txt"));
    }

    [Fact]
    public async Task Accepting_a_deletion_removes_the_file()
    {
        _dir.Write("a.txt", "real");
        var files = Copy();
        await files.DeleteAsync("/work/a.txt");

        await Kiyum.ApplyAsync(files);

        Assert.False(RealExists("a.txt"));
    }

    [Fact]
    public async Task Accepting_clears_the_pending_set()
    {
        var files = Copy();
        await files.WriteTextAsync("/work/a.txt", "one");
        await files.WriteTextAsync("/work/b.txt", "two");

        var report = await Kiyum.ApplyAsync(files);

        Assert.Equal(2, report.Applied.Count);
        Assert.True(files.Stage.IsEmpty);
    }

    [Fact]
    public async Task Accepting_one_file_leaves_the_others_staged()
    {
        var files = Copy();
        await files.WriteTextAsync("/work/a.txt", "one");
        await files.WriteTextAsync("/work/b.txt", "two");

        await Kiyum.ApplyAsync(files, "/work/a.txt");

        Assert.True(RealExists("a.txt"));
        Assert.False(RealExists("b.txt"));
        Assert.Equal(1, files.Stage.Count);
    }

    [Fact]
    public async Task Accepting_an_unstaged_path_does_nothing()
    {
        var files = Copy();

        Assert.True((await Kiyum.ApplyAsync(files, "/work/never.txt")).IsEmpty);
    }

    [Fact]
    public async Task A_file_changed_underneath_conflicts_instead_of_being_overwritten()
    {
        _dir.Write("a.txt", "real");
        var files = Copy();
        await files.WriteTextAsync("/work/a.txt", "agent's version");

        // The user edited it in their own editor while the agent was working.
        _dir.Write("a.txt", "hand-edited");

        var report = await Kiyum.ApplyAsync(files);

        Assert.Equal(["/work/a.txt"], report.Conflicted);
        Assert.Equal("hand-edited", RealText("a.txt"));
    }

    [Fact]
    public async Task A_conflicted_change_stays_staged_so_it_can_be_looked_at_again()
    {
        _dir.Write("a.txt", "real");
        var files = Copy();
        await files.WriteTextAsync("/work/a.txt", "agent's version");
        _dir.Write("a.txt", "hand-edited");

        await Kiyum.ApplyAsync(files);

        Assert.Equal(1, files.Stage.Count);
    }

    [Fact]
    public async Task A_creation_conflicts_if_something_else_created_the_file_first()
    {
        var files = Copy();
        await files.WriteTextAsync("/work/new.txt", "agent's version");

        _dir.Write("new.txt", "someone got there first");

        var report = await Kiyum.ApplyAsync(files);

        Assert.Equal(["/work/new.txt"], report.Conflicted);
        Assert.Equal("someone got there first", RealText("new.txt"));
    }

    [Fact]
    public async Task A_deletion_conflicts_if_the_file_changed_first()
    {
        _dir.Write("a.txt", "real");
        var files = Copy();
        await files.DeleteAsync("/work/a.txt");
        _dir.Write("a.txt", "hand-edited");

        var report = await Kiyum.ApplyAsync(files);

        Assert.Equal(["/work/a.txt"], report.Conflicted);
        Assert.True(RealExists("a.txt"));
    }

    [Fact]
    public async Task One_conflict_does_not_stop_the_others_being_applied()
    {
        _dir.Write("a.txt", "real");
        var files = Copy();
        await files.WriteTextAsync("/work/a.txt", "agent's version");
        await files.WriteTextAsync("/work/b.txt", "fine");
        _dir.Write("a.txt", "hand-edited");

        var report = await Kiyum.ApplyAsync(files);

        Assert.Equal(["/work/b.txt"], report.Applied);
        Assert.Equal(["/work/a.txt"], report.Conflicted);
    }

    [Fact]
    public async Task A_file_too_large_to_snapshot_conflicts_rather_than_being_overwritten()
    {
        _dir.Write("big.txt", new string('x', 500));
        var files = new DemutFileSystem(new HostVirtualFileSystem(
            new VfsMountTable(VfsMount.ForCurrentOs("work", _dir.Path)),
            new VfsOptions { MaxReadBytes = 64 }));
        await files.WriteTextAsync("/work/big.txt", "small");

        var report = await Kiyum.ApplyAsync(files);

        Assert.Equal(["/work/big.txt"], report.Conflicted);
        Assert.Equal(500, RealText("big.txt").Length);
    }
}
