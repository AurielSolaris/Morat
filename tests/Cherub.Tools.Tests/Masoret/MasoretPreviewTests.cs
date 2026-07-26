using Cherub.Tools.Masoret;

namespace Cherub.Tools.Tests.Masoret;

public class MasoretPreviewTests
{
    private static MasoretEdit Edit(string expect, string replacement, bool all = false) =>
        new("/work/a.txt", "abc12345", expect, replacement, all);

    [Fact]
    public void Marks_removed_lines_with_a_minus()
    {
        Assert.Contains("- old", MasoretPreview.Of(Edit("old", "new")));
    }

    [Fact]
    public void Marks_added_lines_with_a_plus()
    {
        Assert.Contains("+ new", MasoretPreview.Of(Edit("old", "new")));
    }

    [Fact]
    public void Shows_removals_before_additions()
    {
        var preview = MasoretPreview.Of(Edit("old", "new"));

        Assert.True(preview.IndexOf("- old", StringComparison.Ordinal)
            < preview.IndexOf("+ new", StringComparison.Ordinal));
    }

    [Fact]
    public void Shows_a_deletion_with_no_added_lines()
    {
        var preview = MasoretPreview.Of(Edit("gone\n", string.Empty));

        Assert.DoesNotContain("+", preview);
    }

    [Fact]
    public void Handles_multiple_lines_on_both_sides()
    {
        var preview = MasoretPreview.Of(Edit("a\nb", "c\nd"));

        Assert.Equal("- a\n- b\n+ c\n+ d", preview.ReplaceLineEndings("\n"));
    }

    [Fact]
    public void Normalises_crlf_input()
    {
        var preview = MasoretPreview.Of(Edit("a\r\nb", string.Empty));

        Assert.Equal("- a\n- b", preview.ReplaceLineEndings("\n"));
    }

    [Fact]
    public void Truncates_a_long_edit()
    {
        var long_ = string.Join('\n', Enumerable.Range(0, 40).Select(i => $"line{i}"));

        var preview = MasoretPreview.Of(Edit(long_, string.Empty)).ReplaceLineEndings("\n");

        Assert.Equal(MasoretPreview.MaxLines + 1, preview.Split('\n').Length);
    }

    [Fact]
    public void Says_how_many_lines_it_hid()
    {
        var long_ = string.Join('\n', Enumerable.Range(0, 40).Select(i => $"line{i}"));

        Assert.Contains($"{40 - MasoretPreview.MaxLines} more lines", MasoretPreview.Of(Edit(long_, string.Empty)));
    }

    [Fact]
    public void Warns_when_the_edit_is_applied_everywhere()
    {
        // A blanket replace is a different decision from a single one; the operator sees which.
        Assert.Contains("every occurrence", MasoretPreview.Of(Edit("a", "b", all: true)));
    }

    [Fact]
    public void Says_nothing_about_scope_for_a_single_edit()
    {
        Assert.DoesNotContain("every occurrence", MasoretPreview.Of(Edit("a", "b")));
    }

    [Fact]
    public void Shows_a_whole_file_write_as_additions_only()
    {
        var preview = MasoretPreview.OfWrite("a\nb").ReplaceLineEndings("\n");

        Assert.StartsWith("+ a\n+ b", preview);
    }

    [Fact]
    public void Warns_that_a_write_replaces_everything()
    {
        Assert.Contains("replacing the whole file", MasoretPreview.OfWrite("a"));
    }

    [Fact]
    public void Sizes_a_write_so_a_large_one_is_visible_even_when_truncated()
    {
        Assert.Contains("(5 characters", MasoretPreview.OfWrite("abcde"));
    }

    [Fact]
    public void Truncates_a_long_write()
    {
        var long_ = string.Join('\n', Enumerable.Range(0, 40).Select(i => $"line{i}"));

        var preview = MasoretPreview.OfWrite(long_).ReplaceLineEndings("\n");

        Assert.Equal(MasoretPreview.MaxLines + 2, preview.Split('\n').Length);
    }

    [Fact]
    public void Renders_an_empty_write_as_the_note_alone()
    {
        Assert.Equal("(0 characters, replacing the whole file)", MasoretPreview.OfWrite(string.Empty));
    }
}
