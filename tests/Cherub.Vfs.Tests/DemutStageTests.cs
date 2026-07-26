using Cherub.Vfs;

namespace Cherub.Vfs.Tests;

public class DemutStageTests
{
    [Fact]
    public void Starts_empty()
    {
        var stage = new DemutStage();

        Assert.True(stage.IsEmpty);
        Assert.Empty(stage.Entries);
    }

    [Fact]
    public void Holds_a_staged_write()
    {
        var stage = new DemutStage();

        stage.Put("/work/a.txt", "new", "old", existed: true);

        Assert.Equal("new", stage.Find("/work/a.txt")!.Staged);
        Assert.False(stage.IsEmpty);
    }

    [Fact]
    public void Reports_nothing_for_a_path_never_staged()
    {
        Assert.Null(new DemutStage().Find("/work/a.txt"));
    }

    [Fact]
    public void A_second_write_keeps_the_original_from_the_first()
    {
        var stage = new DemutStage();
        stage.Put("/work/a.txt", "draft", "old", existed: true);

        // The overlay reads through itself, so "original" the second time would be the agent's
        // own draft. Believing it would diff the draft against the draft and show nothing.
        stage.Put("/work/a.txt", "final", "draft", existed: true);

        var entry = stage.Find("/work/a.txt")!;
        Assert.Equal("old", entry.Original);
        Assert.Equal("final", entry.Staged);
    }

    [Fact]
    public void A_second_write_keeps_that_the_file_never_existed()
    {
        var stage = new DemutStage();
        stage.Put("/work/new.txt", "draft", null, existed: false);

        stage.Put("/work/new.txt", "final", "draft", existed: true);

        Assert.Equal(DemutChangeKind.Created, stage.Find("/work/new.txt")!.Kind);
    }

    [Fact]
    public void Writing_a_file_back_to_its_original_drops_the_change()
    {
        var stage = new DemutStage();
        stage.Put("/work/a.txt", "new", "old", existed: true);

        var result = stage.Put("/work/a.txt", "old", "new", existed: true);

        Assert.Null(result);
        Assert.True(stage.IsEmpty);
    }

    [Fact]
    public void Creating_a_file_then_deleting_it_drops_the_change()
    {
        var stage = new DemutStage();
        stage.Put("/work/new.txt", "hello", null, existed: false);

        stage.Put("/work/new.txt", null, "hello", existed: true);

        Assert.True(stage.IsEmpty);
    }

    [Fact]
    public void Deleting_a_file_that_really_exists_is_kept()
    {
        var stage = new DemutStage();

        stage.Put("/work/a.txt", null, "old", existed: true);

        Assert.Equal(DemutChangeKind.Deleted, stage.Find("/work/a.txt")!.Kind);
    }

    [Fact]
    public void Lists_changes_in_a_stable_order()
    {
        var stage = new DemutStage();
        stage.Put("/work/c.txt", "x", null, existed: false);
        stage.Put("/work/a.txt", "x", null, existed: false);
        stage.Put("/work/b.txt", "x", null, existed: false);

        Assert.Equal(["/work/a.txt", "/work/b.txt", "/work/c.txt"], stage.Entries.Select(e => e.Path));
    }

    [Fact]
    public void Dropping_forgets_one_change()
    {
        var stage = new DemutStage();
        stage.Put("/work/a.txt", "x", null, existed: false);
        stage.Put("/work/b.txt", "x", null, existed: false);

        Assert.True(stage.Drop("/work/a.txt"));
        Assert.Equal(["/work/b.txt"], stage.Entries.Select(e => e.Path));
    }

    [Fact]
    public void Dropping_something_unstaged_reports_false()
    {
        Assert.False(new DemutStage().Drop("/work/a.txt"));
    }

    [Fact]
    public void Clearing_reports_how_much_was_discarded()
    {
        var stage = new DemutStage();
        stage.Put("/work/a.txt", "x", null, existed: false);
        stage.Put("/work/b.txt", "x", null, existed: false);

        Assert.Equal(2, stage.Clear());
        Assert.True(stage.IsEmpty);
    }

    [Fact]
    public void Counts_pending_changes()
    {
        var stage = new DemutStage();
        stage.Put("/work/a.txt", "x", null, existed: false);

        Assert.Equal(1, stage.Count);
    }

    [Fact]
    public void Rejects_a_blank_path()
    {
        Assert.ThrowsAny<ArgumentException>(() => new DemutStage().Put("  ", "x", null, existed: false));
    }
}
