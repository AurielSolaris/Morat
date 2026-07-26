using Cherub.Tools.Masoret;

namespace Cherub.Tools.Tests.Masoret;

public class SimanTests
{
    [Fact]
    public void Marks_are_the_configured_length()
    {
        Assert.Equal(Siman.Length, Siman.Of("hello").Length);
    }

    [Fact]
    public void Marks_are_lowercase_hex()
    {
        Assert.Matches("^[0-9a-f]+$", Siman.Of("hello"));
    }

    [Fact]
    public void The_same_content_always_marks_the_same()
    {
        Assert.Equal(Siman.Of("one\ntwo\n"), Siman.Of("one\ntwo\n"));
    }

    [Fact]
    public void Different_content_marks_differently()
    {
        Assert.NotEqual(Siman.Of("one"), Siman.Of("two"));
    }

    [Fact]
    public void A_single_changed_character_changes_the_mark()
    {
        Assert.NotEqual(Siman.Of("value = 1"), Siman.Of("value = 2"));
    }

    [Fact]
    public void Line_endings_are_part_of_the_content()
    {
        Assert.NotEqual(Siman.Of("a\nb"), Siman.Of("a\r\nb"));
    }

    [Fact]
    public void Empty_content_still_marks()
    {
        Assert.Equal(Siman.Length, Siman.Of(string.Empty).Length);
    }

    [Fact]
    public void Matches_its_own_mark()
    {
        const string content = "one\ntwo\n";

        Assert.True(Siman.Matches(content, Siman.Of(content)));
    }

    [Fact]
    public void Matches_ignoring_case_and_surrounding_space()
    {
        const string content = "one\ntwo\n";

        Assert.True(Siman.Matches(content, $"  {Siman.Of(content).ToUpperInvariant()} "));
    }

    [Fact]
    public void Does_not_match_a_stale_mark()
    {
        Assert.False(Siman.Matches("changed", Siman.Of("original")));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void A_missing_mark_never_matches(string? claimed)
    {
        // "I didn't look" must not pass for "I read it": the whole guarantee rests on this.
        Assert.False(Siman.Matches("anything", claimed));
    }
}
