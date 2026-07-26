using Cherub.Vfs;

namespace Cherub.Vfs.Tests;

public class ZikaronEntryTests
{
    private static ZikaronEntry Entry(string? before, bool existed) =>
        new(1, "/work/a.txt", before, existed, DateTimeOffset.UtcNow);

    [Fact]
    public void A_created_file_can_be_reverted_by_deleting_it()
    {
        Assert.True(Entry(before: null, existed: false).CanRevert);
    }

    [Fact]
    public void A_created_file_reads_as_created()
    {
        Assert.Equal("created /work/a.txt", Entry(before: null, existed: false).Summary);
    }

    [Fact]
    public void An_overwrite_can_be_reverted_by_restoring_the_snapshot()
    {
        Assert.True(Entry(before: "old", existed: true).CanRevert);
    }

    [Fact]
    public void An_overwrite_reads_as_overwritten()
    {
        Assert.Equal("overwrote /work/a.txt", Entry(before: "old", existed: true).Summary);
    }

    [Fact]
    public void A_file_that_existed_but_was_not_snapshotted_cannot_be_reverted()
    {
        // Restoring null over a file that had content would be worse than refusing.
        Assert.False(Entry(before: null, existed: true).CanRevert);
    }

    [Fact]
    public void An_unrecoverable_change_says_so_in_a_listing()
    {
        Assert.Contains("not recoverable", Entry(before: null, existed: true).Summary);
    }

    [Fact]
    public void An_emptied_file_is_still_a_snapshot_worth_restoring()
    {
        Assert.True(Entry(before: string.Empty, existed: true).CanRevert);
    }
}
