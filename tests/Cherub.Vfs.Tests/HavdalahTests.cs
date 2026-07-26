using Cherub.Vfs;

namespace Cherub.Vfs.Tests;

public class HavdalahTests
{
    private static string Diff(string before, string after) =>
        Havdalah.Render(Havdalah.Between(before, after));

    private static string Numbered(int count, string? replace = null, int at = -1) =>
        string.Join('\n', Enumerable.Range(1, count).Select(i => i == at && replace is not null ? replace : $"line{i}"));

    [Fact]
    public void Identical_files_have_no_hunks()
    {
        Assert.Empty(Havdalah.Between("a\nb\n", "a\nb\n"));
    }

    [Fact]
    public void An_empty_file_against_itself_has_no_hunks()
    {
        Assert.Empty(Havdalah.Between(string.Empty, string.Empty));
    }

    [Fact]
    public void A_changed_line_shows_as_a_removal_and_an_addition()
    {
        var diff = Diff("a\nb\nc", "a\nB\nc");

        Assert.Contains("-b", diff);
        Assert.Contains("+B", diff);
    }

    [Fact]
    public void An_unchanged_line_shows_as_context()
    {
        Assert.Contains(" a", Diff("a\nb\nc", "a\nB\nc"));
    }

    [Fact]
    public void A_new_file_is_all_additions()
    {
        var hunk = Assert.Single(Havdalah.Between(string.Empty, "a\nb"));

        Assert.Equal(2, hunk.Added);
        Assert.Equal(0, hunk.Removed);
    }

    [Fact]
    public void An_emptied_file_is_all_removals()
    {
        var hunk = Assert.Single(Havdalah.Between("a\nb", string.Empty));

        Assert.Equal(0, hunk.Added);
        Assert.Equal(2, hunk.Removed);
    }

    [Fact]
    public void An_inserted_line_is_an_addition_rather_than_a_rewrite()
    {
        var hunk = Assert.Single(Havdalah.Between("a\nc", "a\nb\nc"));

        // A diff that reports this as "c removed, b and c added" is technically true and useless.
        Assert.Equal(1, hunk.Added);
        Assert.Equal(0, hunk.Removed);
    }

    [Fact]
    public void A_deleted_line_is_a_removal_rather_than_a_rewrite()
    {
        var hunk = Assert.Single(Havdalah.Between("a\nb\nc", "a\nc"));

        Assert.Equal(0, hunk.Added);
        Assert.Equal(1, hunk.Removed);
    }

    [Fact]
    public void Only_the_changed_region_is_shown()
    {
        var hunk = Assert.Single(Havdalah.Between(Numbered(200), Numbered(200, "changed", at: 100)));

        // One change plus at most three lines of context either side.
        Assert.True(hunk.Lines.Count <= 8, $"showed {hunk.Lines.Count} lines for a one-line change");
    }

    [Fact]
    public void Context_lines_surround_the_change()
    {
        var diff = Diff(Numbered(200), Numbered(200, "changed", at: 100));

        Assert.Contains(" line97", diff);
        Assert.Contains(" line103", diff);
        Assert.DoesNotContain(" line96", diff);
    }

    [Fact]
    public void Distant_changes_become_separate_hunks()
    {
        var after = Numbered(200).Replace("line10\n", "TEN\n").Replace("line150\n", "ONEFIFTY\n");

        Assert.Equal(2, Havdalah.Between(Numbered(200), after).Count);
    }

    [Fact]
    public void Nearby_changes_share_one_hunk()
    {
        var after = Numbered(200).Replace("line100\n", "HUNDRED\n").Replace("line102\n", "TWO\n");

        // Two hunks whose context would overlap read worse than one.
        Assert.Single(Havdalah.Between(Numbered(200), after));
    }

    [Fact]
    public void Hunks_carry_a_unified_header()
    {
        var diff = Diff("a\nb\nc", "a\nB\nc");

        Assert.StartsWith("@@ -1,3 +1,3 @@", diff);
    }

    [Fact]
    public void Removed_lines_are_numbered_from_the_before_file()
    {
        var hunk = Assert.Single(Havdalah.Between("a\nb\nc", "a\nc"));

        var removed = Assert.Single(hunk.Lines, l => l.Mark == DiffMark.Removed);
        Assert.Equal(2, removed.Number);
    }

    [Fact]
    public void Added_lines_are_numbered_from_the_after_file()
    {
        var hunk = Assert.Single(Havdalah.Between("a\nc", "a\nb\nc"));

        var added = Assert.Single(hunk.Lines, l => l.Mark == DiffMark.Added);
        Assert.Equal(2, added.Number);
    }

    [Fact]
    public void Crlf_and_lf_versions_of_the_same_file_do_not_differ()
    {
        // Otherwise every file on Windows reviews as entirely rewritten.
        Assert.Empty(Havdalah.Between("a\r\nb\r\n", "a\nb\n"));
    }

    [Fact]
    public void A_change_region_past_the_comparison_cap_degrades_to_a_block_replacement()
    {
        var before = string.Join('\n', Enumerable.Range(0, Havdalah.MaxCompared + 10).Select(i => $"a{i}"));
        var after = string.Join('\n', Enumerable.Range(0, Havdalah.MaxCompared + 10).Select(i => $"b{i}"));

        var hunk = Assert.Single(Havdalah.Between(before, after));

        Assert.Equal(Havdalah.MaxCompared + 10, hunk.Removed);
        Assert.Equal(Havdalah.MaxCompared + 10, hunk.Added);
    }

    [Fact]
    public void A_small_change_in_a_huge_file_still_gets_a_line_diff()
    {
        // Prefix and suffix trimming is what keeps this below the cap.
        var before = Numbered(20_000);
        var after = Numbered(20_000, "changed", at: 9_000);

        var hunk = Assert.Single(Havdalah.Between(before, after));

        Assert.Equal(1, hunk.Added);
        Assert.Equal(1, hunk.Removed);
    }

    [Fact]
    public void Rendering_nothing_produces_nothing()
    {
        Assert.Equal(string.Empty, Havdalah.Render([]));
    }
}
