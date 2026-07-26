using Cherub.Vfs;

namespace Cherub.Vfs.Tests;

public class DemutEntryTests
{
    private static DemutEntry Entry(string? staged, string? original, bool existed) =>
        new("/work/a.txt", staged, original, existed);

    [Fact]
    public void Staging_over_a_file_that_was_not_there_is_a_creation()
    {
        Assert.Equal(DemutChangeKind.Created, Entry("new", null, existed: false).Kind);
    }

    [Fact]
    public void Staging_over_an_existing_file_is_a_modification()
    {
        Assert.Equal(DemutChangeKind.Modified, Entry("new", "old", existed: true).Kind);
    }

    [Fact]
    public void Staging_nothing_over_an_existing_file_is_a_deletion()
    {
        Assert.Equal(DemutChangeKind.Deleted, Entry(null, "old", existed: true).Kind);
    }

    [Fact]
    public void Each_kind_reads_plainly_in_a_listing()
    {
        Assert.Equal("create /work/a.txt", Entry("new", null, existed: false).Summary);
        Assert.Equal("modify /work/a.txt", Entry("new", "old", existed: true).Summary);
        Assert.Equal("delete /work/a.txt", Entry(null, "old", existed: true).Summary);
    }

    [Fact]
    public void A_real_change_has_an_effect()
    {
        Assert.True(Entry("new", "old", existed: true).HasEffect);
    }

    [Fact]
    public void Editing_a_file_back_to_what_it_was_has_no_effect()
    {
        Assert.False(Entry("same", "same", existed: true).HasEffect);
    }

    [Fact]
    public void Creating_a_file_and_deleting_it_again_has_no_effect()
    {
        Assert.False(Entry(null, null, existed: false).HasEffect);
    }

    [Fact]
    public void Emptying_a_file_that_had_content_has_an_effect()
    {
        Assert.True(Entry(string.Empty, "old", existed: true).HasEffect);
    }

    [Fact]
    public void A_modification_still_matches_when_the_real_file_is_untouched()
    {
        Assert.True(Entry("new", "old", existed: true).StillMatches("old"));
    }

    [Fact]
    public void A_modification_stops_matching_once_the_real_file_moves_on()
    {
        // This is the case that separates applying a change from destroying someone's work.
        Assert.False(Entry("new", "old", existed: true).StillMatches("edited elsewhere"));
    }

    [Fact]
    public void A_modification_stops_matching_if_the_real_file_is_gone()
    {
        Assert.False(Entry("new", "old", existed: true).StillMatches(null));
    }

    [Fact]
    public void A_creation_still_matches_while_nothing_is_there()
    {
        Assert.True(Entry("new", null, existed: false).StillMatches(null));
    }

    [Fact]
    public void A_creation_stops_matching_once_something_else_has_created_the_file()
    {
        Assert.False(Entry("new", null, existed: false).StillMatches("someone got there first"));
    }
}
