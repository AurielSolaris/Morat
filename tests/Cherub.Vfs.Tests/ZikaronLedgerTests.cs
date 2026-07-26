using Cherub.Vfs;

namespace Cherub.Vfs.Tests;

public class ZikaronLedgerTests
{
    [Fact]
    public void Numbers_entries_from_one()
    {
        var ledger = new ZikaronLedger();

        Assert.Equal(1, ledger.Record("/work/a.txt", null, existed: false).Number);
        Assert.Equal(2, ledger.Record("/work/b.txt", null, existed: false).Number);
    }

    [Fact]
    public void Keeps_entries_oldest_first()
    {
        var ledger = new ZikaronLedger();
        ledger.Record("/work/a.txt", null, existed: false);
        ledger.Record("/work/b.txt", null, existed: false);

        Assert.Equal(["/work/a.txt", "/work/b.txt"], ledger.Entries.Select(e => e.Path));
    }

    [Fact]
    public void Finds_an_entry_by_number()
    {
        var ledger = new ZikaronLedger();
        ledger.Record("/work/a.txt", null, existed: false);
        var second = ledger.Record("/work/b.txt", "old", existed: true);

        Assert.Equal(second, ledger.Find(second.Number));
    }

    [Fact]
    public void Reports_a_number_it_never_issued()
    {
        Assert.Null(new ZikaronLedger().Find(7));
    }

    [Fact]
    public void Reports_nothing_to_undo_when_empty()
    {
        Assert.Null(new ZikaronLedger().Last());
    }

    [Fact]
    public void The_last_entry_is_the_newest()
    {
        var ledger = new ZikaronLedger();
        ledger.Record("/work/a.txt", null, existed: false);
        var newest = ledger.Record("/work/b.txt", null, existed: false);

        Assert.Equal(newest, ledger.Last());
    }

    [Fact]
    public void Drops_the_oldest_entry_past_capacity()
    {
        var ledger = new ZikaronLedger(capacity: 2);
        ledger.Record("/work/a.txt", null, existed: false);
        ledger.Record("/work/b.txt", null, existed: false);
        ledger.Record("/work/c.txt", null, existed: false);

        Assert.Equal(["/work/b.txt", "/work/c.txt"], ledger.Entries.Select(e => e.Path));
    }

    [Fact]
    public void Never_reissues_a_dropped_number()
    {
        // An undo typed from a stale listing must miss rather than revert the wrong change.
        var ledger = new ZikaronLedger(capacity: 1);
        ledger.Record("/work/a.txt", null, existed: false);
        ledger.Record("/work/b.txt", null, existed: false);

        Assert.Null(ledger.Find(1));
        Assert.Equal(2, ledger.Last()!.Number);
    }

    [Fact]
    public void Rejects_a_capacity_below_one()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ZikaronLedger(capacity: 0));
    }

    [Fact]
    public void Rejects_a_blank_path()
    {
        Assert.Throws<ArgumentException>(() => new ZikaronLedger().Record("  ", null, existed: false));
    }

    [Fact]
    public void Stamps_entries_with_the_time_they_were_recorded()
    {
        var before = DateTimeOffset.UtcNow;

        var entry = new ZikaronLedger().Record("/work/a.txt", null, existed: false);

        Assert.InRange(entry.At, before, DateTimeOffset.UtcNow);
    }
}
