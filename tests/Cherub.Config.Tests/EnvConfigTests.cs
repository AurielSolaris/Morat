using Cherub.Config;

namespace Cherub.Config.Tests;

public class EnvConfigTests
{
    private static EnvConfig Sample() => new(
        new Dictionary<string, string> { ["CHERUB_MODEL"] = "m", ["CHERUB_PROVIDER"] = "ollama" },
        "abc123");

    [Fact]
    public void Serialized_output_says_it_is_generated_and_how_to_rebuild()
    {
        var text = Sample().Serialize();

        Assert.Contains("GENERATED FILE", text);
        Assert.Contains("cherub repair-env", text);
        Assert.Contains("config.cfg", text);
    }

    [Fact]
    public void Round_trips_through_parse()
    {
        Assert.True(EnvConfig.TryParse(Sample().Serialize(), out var parsed, out _));

        Assert.Equal("m", parsed.Values["CHERUB_MODEL"]);
        Assert.Equal("ollama", parsed.Values["CHERUB_PROVIDER"]);
        Assert.Equal("abc123", parsed.SourceHash);
    }

    [Fact]
    public void Keys_are_written_in_a_stable_order()
    {
        var first = Sample().Serialize();
        var second = new EnvConfig(
            new Dictionary<string, string> { ["CHERUB_PROVIDER"] = "ollama", ["CHERUB_MODEL"] = "m" },
            "abc123").Serialize();

        Assert.Equal(first, second);
    }

    [Fact]
    public void Comments_and_blank_lines_are_ignored()
    {
        Assert.True(EnvConfig.TryParse("# a comment\n\nCHERUB_MODEL=m\n", out var parsed, out _));

        Assert.Equal("m", Assert.Single(parsed.Values).Value);
    }

    [Fact]
    public void A_value_containing_an_equals_sign_survives()
    {
        Assert.True(EnvConfig.TryParse("CHERUB_BASE_URL=https://x.test/v1?a=b\n", out var parsed, out _));

        Assert.Equal("https://x.test/v1?a=b", parsed.Values["CHERUB_BASE_URL"]);
    }

    [Theory]
    [InlineData("this is not a pair")]
    [InlineData("=novalue")]
    public void A_malformed_line_is_reported_as_corruption(string line)
    {
        Assert.False(EnvConfig.TryParse($"CHERUB_MODEL=m\n{line}\n", out _, out var error));

        Assert.Contains("line 2", error);
    }

    [Fact]
    public void A_file_without_a_hash_parses_with_none()
    {
        Assert.True(EnvConfig.TryParse("CHERUB_MODEL=m\n", out var parsed, out _));

        Assert.Null(parsed.SourceHash);
    }
}
