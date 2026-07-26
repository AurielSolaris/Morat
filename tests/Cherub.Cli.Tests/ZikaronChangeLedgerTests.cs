using Cherub.Vfs;

namespace Cherub.Cli.Tests;

public class ZikaronChangeLedgerTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("cherub-zikaron-");
    private readonly ZikaronFileSystem _files;
    private readonly ZikaronChangeLedger _ledger;

    public ZikaronChangeLedgerTests()
    {
        _files = new ZikaronFileSystem(new HostVirtualFileSystem(
            new VfsMountTable(VfsMount.ForCurrentOs("work", _root.FullName))));
        _ledger = new ZikaronChangeLedger(_files);
    }

    public void Dispose() => _root.Delete(recursive: true);

    [Fact]
    public void Lists_nothing_before_the_agent_has_written_anything()
    {
        Assert.Empty(_ledger.List());
    }

    [Fact]
    public async Task Lists_a_write_with_its_number_and_description()
    {
        await _files.WriteTextAsync("/work/a.txt", "one");

        var change = Assert.Single(_ledger.List());
        Assert.Equal(1, change.Number);
        Assert.Equal("created /work/a.txt", change.Description);
    }

    [Fact]
    public async Task Lists_changes_oldest_first()
    {
        await _files.WriteTextAsync("/work/a.txt", "one");
        await _files.WriteTextAsync("/work/b.txt", "two");

        Assert.Equal([1, 2], _ledger.List().Select(c => c.Number));
    }

    [Fact]
    public async Task Undoing_with_no_number_takes_back_the_last_write()
    {
        await _files.WriteTextAsync("/work/a.txt", "one");
        await _files.WriteTextAsync("/work/a.txt", "two");

        var undone = await _ledger.UndoAsync(null);

        Assert.Equal(2, undone!.Number);
        Assert.Equal("one", await _files.ReadTextAsync("/work/a.txt"));
    }

    [Fact]
    public async Task Undoing_a_creation_removes_the_file_from_disk()
    {
        await _files.WriteTextAsync("/work/a.txt", "one");

        await _ledger.UndoAsync(null);

        Assert.False(File.Exists(Path.Combine(_root.FullName, "a.txt")));
    }

    [Fact]
    public async Task Undoes_a_numbered_change()
    {
        await _files.WriteTextAsync("/work/a.txt", "one");
        await _files.WriteTextAsync("/work/a.txt", "two");
        await _files.WriteTextAsync("/work/a.txt", "three");

        var undone = await _ledger.UndoAsync(2);

        Assert.Equal(2, undone!.Number);
        Assert.Equal("one", await _files.ReadTextAsync("/work/a.txt"));
    }

    [Fact]
    public async Task Reports_a_change_number_that_does_not_exist()
    {
        Assert.Null(await _ledger.UndoAsync(42));
    }

    [Fact]
    public async Task Reports_nothing_to_undo_on_a_clean_session()
    {
        Assert.Null(await _ledger.UndoAsync(null));
    }

    [Fact]
    public async Task An_undo_shows_up_as_a_change_of_its_own()
    {
        await _files.WriteTextAsync("/work/a.txt", "one");

        await _ledger.UndoAsync(null);

        Assert.Equal(2, _ledger.List().Count);
    }
}
