using Cherub.Vfs;

namespace Cherub.Vfs.Tests;

public class TavnitTests
{
    [Theory]
    [InlineData("*.cs", "/work/Program.cs")]
    [InlineData("*.cs", "/work/src/deep/Program.cs")]
    [InlineData("/work/*.cs", "/work/Program.cs")]
    [InlineData("Program.cs", "/work/src/Program.cs")]
    [InlineData("src/*.cs", "/work/src/Program.cs")]
    public void Matches_a_bare_pattern_anywhere_in_the_path(string pattern, string path)
    {
        Assert.True(new Tavnit(pattern).Matches(path));
    }

    [Fact]
    public void An_anchored_pattern_matches_only_from_the_root()
    {
        Assert.False(new Tavnit("/work/*.cs").Matches("/work/src/Program.cs"));
    }

    [Fact]
    public void A_star_does_not_cross_a_separator()
    {
        Assert.False(new Tavnit("/work/*.cs").Matches("/work/a/b.cs"));
    }

    [Fact]
    public void A_double_star_crosses_separators()
    {
        Assert.True(new Tavnit("/work/**/*.cs").Matches("/work/a/b/c.cs"));
    }

    [Fact]
    public void A_double_star_also_matches_no_directories_at_all()
    {
        Assert.True(new Tavnit("/work/**/*.cs").Matches("/work/c.cs"));
    }

    [Fact]
    public void A_question_mark_matches_exactly_one_character()
    {
        var tavnit = new Tavnit("/work/a?.cs");

        Assert.True(tavnit.Matches("/work/ab.cs"));
        Assert.False(tavnit.Matches("/work/abc.cs"));
    }

    [Fact]
    public void A_character_class_matches_any_of_its_members()
    {
        var tavnit = new Tavnit("/work/[abc].txt");

        Assert.True(tavnit.Matches("/work/b.txt"));
        Assert.False(tavnit.Matches("/work/d.txt"));
    }

    [Fact]
    public void A_range_class_matches_across_the_range()
    {
        Assert.True(new Tavnit("/work/[a-z].txt").Matches("/work/q.txt"));
    }

    [Fact]
    public void A_negated_class_excludes_its_members()
    {
        var tavnit = new Tavnit("/work/[!abc].txt");

        Assert.False(tavnit.Matches("/work/a.txt"));
        Assert.True(tavnit.Matches("/work/z.txt"));
    }

    [Fact]
    public void An_unclosed_bracket_is_a_literal_bracket()
    {
        Assert.True(new Tavnit("/work/[a.txt").Matches("/work/[a.txt"));
    }

    [Fact]
    public void Dots_are_literal_rather_than_regex_wildcards()
    {
        Assert.False(new Tavnit("/work/a.cs").Matches("/work/axcs"));
    }

    [Fact]
    public void Ignores_case_by_default()
    {
        Assert.True(new Tavnit("*.CS").Matches("/work/program.cs"));
    }

    [Fact]
    public void Respects_case_when_asked_to()
    {
        Assert.False(new Tavnit("*.CS", caseSensitive: true).Matches("/work/program.cs"));
    }

    [Fact]
    public void Matches_a_virtual_path_directly()
    {
        Assert.True(new Tavnit("*.cs").Matches(VirtualPath.Parse("/work/Program.cs")));
    }

    [Fact]
    public void Keeps_the_pattern_it_was_given_for_reporting()
    {
        Assert.Equal("*.cs", new Tavnit("*.cs").Pattern);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Rejects_a_blank_pattern(string? pattern)
    {
        Assert.ThrowsAny<ArgumentException>(() => new Tavnit(pattern!));
    }
}
