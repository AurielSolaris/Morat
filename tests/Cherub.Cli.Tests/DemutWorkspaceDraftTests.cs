using Cherub.Vfs;

namespace Cherub.Cli.Tests;

public class DemutWorkspaceDraftTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("cherub-draft-");
    private readonly DemutFileSystem _files;
    private readonly DemutWorkspaceDraft _draft;

    public DemutWorkspaceDraftTests()
    {
        _files = new DemutFileSystem(new HostVirtualFileSystem(
            new VfsMountTable(VfsMount.ForCurrentOs("work", _root.FullName))));
        _draft = new DemutWorkspaceDraft(_files);
    }

    public void Dispose() => _root.Delete(recursive: true);

    private void OnDisk(string relative, string content) =>
        File.WriteAllText(Path.Combine(_root.FullName, relative), content);

    private string FromDisk(string relative) => File.ReadAllText(Path.Combine(_root.FullName, relative));

    [Fact]
    public void Reports_nothing_pending_on_a_clean_working_copy()
    {
        Assert.Empty(_draft.Pending());
    }

    [Fact]
    public async Task Lists_a_creation_with_its_line_count()
    {
        await _files.WriteTextAsync("/work/new.txt", "one\ntwo");

        var change = Assert.Single(_draft.Pending());
        Assert.Equal("/work/new.txt", change.Path);
        Assert.Equal("create /work/new.txt", change.Description);
        Assert.Equal(2, change.Added);
        Assert.Equal(0, change.Removed);
    }

    [Fact]
    public async Task Lists_a_modification_with_both_counts()
    {
        OnDisk("a.txt", "one\ntwo");
        await _files.WriteTextAsync("/work/a.txt", "one\nTWO");

        var change = Assert.Single(_draft.Pending());
        Assert.Equal(1, change.Added);
        Assert.Equal(1, change.Removed);
    }

    [Fact]
    public async Task Lists_a_file_it_could_not_snapshot_without_pretending_to_count_it()
    {
        OnDisk("big.txt", new string('x', 500));
        var files = new DemutFileSystem(new HostVirtualFileSystem(
            new VfsMountTable(VfsMount.ForCurrentOs("work", _root.FullName)),
            new VfsOptions { MaxReadBytes = 64 }));
        await files.WriteTextAsync("/work/big.txt", "small");

        var change = Assert.Single(new DemutWorkspaceDraft(files).Pending());

        Assert.Equal(0, change.Added);
        Assert.Equal(0, change.Removed);
    }

    [Fact]
    public async Task Diffs_everything_pending()
    {
        await _files.WriteTextAsync("/work/a.txt", "one");
        await _files.WriteTextAsync("/work/b.txt", "two");

        var diff = _draft.Diff(null);

        Assert.Contains("/work/a.txt", diff);
        Assert.Contains("/work/b.txt", diff);
    }

    [Fact]
    public async Task Diffs_one_file()
    {
        await _files.WriteTextAsync("/work/a.txt", "one");
        await _files.WriteTextAsync("/work/b.txt", "two");

        Assert.DoesNotContain("/work/b.txt", _draft.Diff("/work/a.txt"));
    }

    [Fact]
    public void Diffing_an_unstaged_path_returns_nothing_for_the_shell_to_report()
    {
        Assert.Equal(string.Empty, _draft.Diff("/work/never.txt"));
    }

    [Fact]
    public async Task Accepting_writes_through_to_the_project()
    {
        await _files.WriteTextAsync("/work/new.txt", "hello");

        var outcome = await _draft.AcceptAsync(null);

        Assert.Equal(["/work/new.txt"], outcome.Applied);
        Assert.Equal("hello", FromDisk("new.txt"));
    }

    [Fact]
    public async Task Accepting_reports_a_file_that_changed_underneath()
    {
        OnDisk("a.txt", "original");
        await _files.WriteTextAsync("/work/a.txt", "agent's version");
        OnDisk("a.txt", "hand-edited");

        var outcome = await _draft.AcceptAsync(null);

        Assert.Empty(outcome.Applied);
        Assert.Equal(["/work/a.txt"], outcome.Conflicted);
        Assert.Equal("hand-edited", FromDisk("a.txt"));
    }

    [Fact]
    public async Task Rejecting_discards_everything_and_reports_how_much()
    {
        await _files.WriteTextAsync("/work/a.txt", "one");
        await _files.WriteTextAsync("/work/b.txt", "two");

        Assert.Equal(2, _draft.Reject(null));
        Assert.True(_files.Stage.IsEmpty);
    }

    [Fact]
    public async Task Rejecting_one_file_leaves_the_rest()
    {
        await _files.WriteTextAsync("/work/a.txt", "one");
        await _files.WriteTextAsync("/work/b.txt", "two");

        Assert.Equal(1, _draft.Reject("/work/a.txt"));
        Assert.Equal(["/work/b.txt"], _files.Stage.Entries.Select(e => e.Path));
    }

    [Fact]
    public async Task Rejecting_never_touches_the_project()
    {
        OnDisk("a.txt", "original");
        await _files.WriteTextAsync("/work/a.txt", "agent's version");

        _draft.Reject(null);

        Assert.Equal("original", FromDisk("a.txt"));
    }

    [Fact]
    public void Rejecting_an_unstaged_path_reports_nothing_dropped()
    {
        Assert.Equal(0, _draft.Reject("/work/never.txt"));
    }

    [Fact]
    public async Task A_path_is_canonicalised_before_it_is_matched()
    {
        await _files.WriteTextAsync("/work/a.txt", "one");

        Assert.Equal(1, _draft.Reject("/work/./sub/../a.txt"));
    }
}
