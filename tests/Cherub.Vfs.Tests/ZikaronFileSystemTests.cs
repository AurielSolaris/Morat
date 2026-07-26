using Cherub.Vfs;

namespace Cherub.Vfs.Tests;

public class ZikaronFileSystemTests
{
    private const string Path = "/work/a.txt";

    private static (ZikaronFileSystem Files, MemoryFileSystem Inner) Wrapped(string? seed = null)
    {
        var inner = new MemoryFileSystem();
        if (seed is not null)
        {
            inner.Seed(Path, seed);
        }

        return (new ZikaronFileSystem(inner), inner);
    }

    [Fact]
    public async Task Records_an_overwrite_with_what_it_displaced()
    {
        var (files, _) = Wrapped("old");

        await files.WriteTextAsync(Path, "new");

        var entry = Assert.Single(files.Ledger.Entries);
        Assert.Equal("old", entry.Before);
        Assert.True(entry.Existed);
    }

    [Fact]
    public async Task Records_a_creation_as_having_displaced_nothing()
    {
        var (files, _) = Wrapped();

        await files.WriteTextAsync(Path, "new");

        var entry = Assert.Single(files.Ledger.Entries);
        Assert.Null(entry.Before);
        Assert.False(entry.Existed);
    }

    [Fact]
    public async Task Passes_the_write_through()
    {
        var (files, inner) = Wrapped();

        await files.WriteTextAsync(Path, "new");

        Assert.Equal("new", inner.Content(Path));
    }

    [Fact]
    public async Task Undoing_an_overwrite_puts_the_old_content_back()
    {
        var (files, inner) = Wrapped("old");
        await files.WriteTextAsync(Path, "new");

        await files.RevertLastAsync();

        Assert.Equal("old", inner.Content(Path));
    }

    [Fact]
    public async Task Undoing_a_creation_deletes_the_file()
    {
        var (files, inner) = Wrapped();
        await files.WriteTextAsync(Path, "new");

        await files.RevertLastAsync();

        Assert.Null(inner.Content(Path));
        Assert.Equal([Path], inner.Deleted);
    }

    [Fact]
    public async Task Reports_which_change_it_undid()
    {
        var (files, _) = Wrapped("old");
        await files.WriteTextAsync(Path, "new");

        var undone = await files.RevertLastAsync();

        Assert.Equal(1, undone!.Number);
    }

    [Fact]
    public async Task An_undo_is_itself_recorded_so_it_can_be_undone()
    {
        var (files, inner) = Wrapped("old");
        await files.WriteTextAsync(Path, "new");
        await files.RevertLastAsync();

        await files.RevertLastAsync();

        Assert.Equal("new", inner.Content(Path));
    }

    [Fact]
    public async Task Undoes_a_specific_change_by_number()
    {
        var (files, inner) = Wrapped("first");
        await files.WriteTextAsync(Path, "second");
        await files.WriteTextAsync(Path, "third");

        await files.RevertAsync(1);

        Assert.Equal("first", inner.Content(Path));
    }

    [Fact]
    public async Task Reports_an_unknown_change_number()
    {
        var (files, _) = Wrapped();

        Assert.Null(await files.RevertAsync(99));
    }

    [Fact]
    public async Task Reports_nothing_to_undo_on_a_clean_session()
    {
        var (files, _) = Wrapped();

        Assert.Null(await files.RevertLastAsync());
    }

    [Fact]
    public async Task Records_a_delete_so_it_can_be_undone()
    {
        var (files, inner) = Wrapped("content");

        await files.DeleteAsync(Path);
        await files.RevertLastAsync();

        Assert.Equal("content", inner.Content(Path));
    }

    [Fact]
    public async Task Refuses_to_undo_a_change_it_could_not_snapshot()
    {
        var (files, inner) = Wrapped("huge");
        inner.Unreadable.Add(Path);

        await files.WriteTextAsync(Path, "new");

        var ex = await Assert.ThrowsAsync<VfsException>(() => files.RevertLastAsync());
        Assert.Contains("cannot be undone", ex.Message);
    }

    [Fact]
    public async Task Does_not_delete_a_file_it_failed_to_snapshot()
    {
        // The dangerous case: "existed but not captured" must never be read as "did not exist".
        var (files, inner) = Wrapped("huge");
        inner.Unreadable.Add(Path);
        await files.WriteTextAsync(Path, "new");

        await Assert.ThrowsAsync<VfsException>(() => files.RevertLastAsync());

        Assert.Empty(inner.Deleted);
    }

    [Fact]
    public async Task Records_nothing_when_the_write_fails()
    {
        var files = new ZikaronFileSystem(new ThrowingFileSystem());

        await Assert.ThrowsAsync<VfsException>(() => files.WriteTextAsync(Path, "new"));

        Assert.Empty(files.Ledger.Entries);
    }

    [Fact]
    public async Task Leaves_reads_and_listings_alone()
    {
        var (files, _) = Wrapped("content");

        Assert.Equal("content", await files.ReadTextAsync(Path));
        Assert.True(await files.ExistsAsync(Path));
        Assert.Empty(await files.ListAsync("/work"));
        Assert.Empty(files.Ledger.Entries);
    }

    [Fact]
    public void Accepts_a_ledger_so_the_capacity_can_be_configured()
    {
        var ledger = new ZikaronLedger(capacity: 5);

        Assert.Same(ledger, new ZikaronFileSystem(new MemoryFileSystem(), ledger).Ledger);
    }
}
