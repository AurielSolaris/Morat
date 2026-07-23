using Cherub.Config.Jsonx;

namespace Cherub.Config.Tests.Jsonx;

public class JsonxScannerTests
{
    [Fact]
    public void Finds_one_object()
    {
        Assert.Equal(["""{ "a": 1 }"""], JsonxScanner.Split("""{ "a": 1 }"""));
    }

    [Fact]
    public void Finds_each_object_on_its_own_line()
    {
        var spans = JsonxScanner.Split("""
            { "a": 1 }
            { "b": 2 }
            """);

        Assert.Equal(2, spans.Count);
        Assert.Equal("""{ "b": 2 }""", spans[1]);
    }

    [Fact]
    public void Nested_braces_do_not_split_a_document()
    {
        var spans = JsonxScanner.Split("""{ "http": { "nested": { "deep": true } } }""");

        Assert.Single(spans);
    }

    [Fact]
    public void A_brace_inside_a_string_is_not_structure()
    {
        var spans = JsonxScanner.Split("""{ "prompt": "use { and } freely" }""");

        Assert.Single(spans);
    }

    [Fact]
    public void An_escaped_quote_does_not_end_a_string()
    {
        var spans = JsonxScanner.Split("""{ "prompt": "say \"hi\" }" }""");

        Assert.Single(spans);
    }

    [Fact]
    public void Braces_inside_comments_are_ignored()
    {
        var spans = JsonxScanner.Split("""
            // { not a document }
            { "a": 1 }
            /* } neither is this { */
            { "b": 2 }
            """);

        Assert.Equal(2, spans.Count);
    }

    [Fact]
    public void Whitespace_and_comments_alone_yield_nothing()
    {
        Assert.Empty(JsonxScanner.Split("  \n // just a note \n /* and another */ \n"));
        Assert.Empty(JsonxScanner.Split(""));
    }

    [Fact]
    public void Rejects_a_top_level_array()
    {
        Assert.Throws<JsonxException>(() => JsonxScanner.Split("""["a"]"""));
    }

    [Fact]
    public void Rejects_stray_text_between_documents()
    {
        Assert.Throws<JsonxException>(() => JsonxScanner.Split("""{ "a": 1 } oops { "b": 2 }"""));
    }

    [Theory]
    [InlineData("""{ "a": 1 """)]
    [InlineData("""{ "a": "unterminated }""")]
    [InlineData("""{ "a": 1 } /* unterminated""")]
    public void Rejects_an_unclosed_value(string text)
    {
        Assert.Throws<JsonxException>(() => JsonxScanner.Split(text));
    }

    [Fact]
    public void Rejects_an_unbalanced_closing_brace()
    {
        Assert.Throws<JsonxException>(() => JsonxScanner.Split("""{ "a": 1 }}"""));
    }
}
