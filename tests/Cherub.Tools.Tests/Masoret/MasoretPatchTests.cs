using Cherub.Tools.Masoret;

namespace Cherub.Tools.Tests.Masoret;

public class MasoretPatchTests
{
    private const string Content = "alpha\nbeta\ngamma\n";

    private static MasoretEdit Edit(
        string expect,
        string replacement,
        string? siman = null,
        bool all = false,
        string content = Content) =>
        new("/work/a.txt", siman ?? Siman.Of(content), expect, replacement, all);

    [Fact]
    public void Replaces_the_anchored_text()
    {
        var result = MasoretPatch.Apply(Content, Edit("beta", "delta"));

        Assert.Equal("alpha\ndelta\ngamma\n", result.Content);
    }

    [Fact]
    public void Reports_one_replacement()
    {
        Assert.Equal(1, MasoretPatch.Apply(Content, Edit("beta", "delta")).Replacements);
    }

    [Fact]
    public void Hands_back_the_new_mark_so_the_next_edit_needs_no_re_read()
    {
        var result = MasoretPatch.Apply(Content, Edit("beta", "delta"));

        Assert.Equal(Siman.Of(result.Content), result.Siman);
    }

    [Fact]
    public void Replaces_only_the_first_match_when_it_is_unique()
    {
        var result = MasoretPatch.Apply("x\nkeep\nx\n", Edit("keep", "kept", content: "x\nkeep\nx\n"));

        Assert.Equal("x\nkept\nx\n", result.Content);
    }

    [Fact]
    public void An_empty_replacement_deletes_the_anchor()
    {
        var result = MasoretPatch.Apply(Content, Edit("beta\n", string.Empty));

        Assert.Equal("alpha\ngamma\n", result.Content);
    }

    [Fact]
    public void Spans_multiple_lines()
    {
        var result = MasoretPatch.Apply(Content, Edit("beta\ngamma\n", "only\n"));

        Assert.Equal("alpha\nonly\n", result.Content);
    }

    [Fact]
    public void Refuses_a_stale_mark()
    {
        var ex = Assert.Throws<MasoretException>(
            () => MasoretPatch.Apply(Content, Edit("beta", "delta", siman: "deadbeef")));

        Assert.Contains("changed since you read it", ex.Message);
    }

    [Fact]
    public void Names_the_current_mark_when_refusing_a_stale_one()
    {
        var ex = Assert.Throws<MasoretException>(
            () => MasoretPatch.Apply(Content, Edit("beta", "delta", siman: "deadbeef")));

        Assert.Contains(Siman.Of(Content), ex.Message);
    }

    [Fact]
    public void Refuses_a_missing_mark()
    {
        Assert.Throws<MasoretException>(() => MasoretPatch.Apply(Content, Edit("beta", "delta", siman: "")));
    }

    [Fact]
    public void Refuses_an_anchor_that_is_not_there()
    {
        var ex = Assert.Throws<MasoretException>(() => MasoretPatch.Apply(Content, Edit("epsilon", "x")));

        Assert.Contains("does not appear", ex.Message);
    }

    [Fact]
    public void Refuses_an_ambiguous_anchor()
    {
        const string doubled = "dup\nmiddle\ndup\n";

        var ex = Assert.Throws<MasoretException>(
            () => MasoretPatch.Apply(doubled, Edit("dup", "x", content: doubled)));

        Assert.Contains("appears 2 times", ex.Message);
    }

    [Fact]
    public void Replaces_every_occurrence_when_asked()
    {
        const string doubled = "dup\nmiddle\ndup\n";

        var result = MasoretPatch.Apply(doubled, Edit("dup", "x", all: true, content: doubled));

        Assert.Equal("x\nmiddle\nx\n", result.Content);
        Assert.Equal(2, result.Replacements);
    }

    [Fact]
    public void Refuses_an_empty_anchor()
    {
        var ex = Assert.Throws<MasoretException>(() => MasoretPatch.Apply(Content, Edit(string.Empty, "x")));

        Assert.Contains("fs_write", ex.Message);
    }

    [Fact]
    public void Checks_the_mark_before_the_anchor()
    {
        // Otherwise a stale file reports "anchor not found" and the agent re-reads for the wrong
        // reason, or worse, invents a different anchor until one sticks.
        var ex = Assert.Throws<MasoretException>(
            () => MasoretPatch.Apply(Content, Edit("nowhere", "x", siman: "deadbeef")));

        Assert.Contains("changed since you read it", ex.Message);
    }

    [Fact]
    public void Matches_an_lf_anchor_against_a_crlf_file()
    {
        const string crlf = "alpha\r\nbeta\r\ngamma\r\n";

        var result = MasoretPatch.Apply(crlf, Edit("beta\ngamma\n", "delta\n", content: crlf));

        Assert.Equal("alpha\r\ndelta\r\n", result.Content);
    }

    [Fact]
    public void Keeps_an_exact_match_in_a_file_that_mixes_endings()
    {
        const string mixed = "a\r\nb\nb\r\n";

        // "b\n" is present literally, so the literal match wins and the CRLF fallback is not reached.
        var result = MasoretPatch.Apply(mixed, Edit("b\nb", "z", content: mixed));

        Assert.Equal("a\r\nz\r\n", result.Content);
    }

    [Fact]
    public void An_anchor_matching_itself_is_a_no_op_that_still_succeeds()
    {
        var result = MasoretPatch.Apply(Content, Edit("beta", "beta"));

        Assert.Equal(Content, result.Content);
        Assert.Equal(Siman.Of(Content), result.Siman);
    }
}
