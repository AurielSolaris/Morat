using Cherub.Config.Jsonx;

namespace Cherub.Config.Tests.Jsonx;

public class JsonxParserTests
{
    [Fact]
    public void Reads_plain_json()
    {
        var result = JsonxParser.Parse("""{ "provider": "ollama" }""");

        Assert.Equal("ollama", result["provider"]!.GetValue<string>());
    }

    [Fact]
    public void Ignores_line_and_block_comments()
    {
        var result = JsonxParser.Parse("""
            // which backend to use
            {
              /* the vendor */
              "provider": "mistral", // inline
              "model": "some-model"
            }
            """);

        Assert.Equal("mistral", result["provider"]!.GetValue<string>());
        Assert.Equal("some-model", result["model"]!.GetValue<string>());
    }

    [Fact]
    public void Allows_trailing_commas()
    {
        var result = JsonxParser.Parse("""{ "provider": "openai", "maxTokens": 8000, }""");

        Assert.Equal(8000, result["maxTokens"]!.GetValue<int>());
    }

    [Fact]
    public void Merges_newline_delimited_objects_in_order()
    {
        var result = JsonxParser.Parse("""
            { "provider": "openai", "model": "first" }
            { "model": "second" }
            """);

        Assert.Equal("openai", result["provider"]!.GetValue<string>());
        Assert.Equal("second", result["model"]!.GetValue<string>());
    }

    [Fact]
    public void Merges_nested_objects_rather_than_replacing_them()
    {
        var result = JsonxParser.Parse("""
            { "http": { "timeoutSeconds": 30, "allowPrivateNetwork": false } }
            { "http": { "timeoutSeconds": 5 } }
            """);

        var http = result["http"]!.AsObject();
        Assert.Equal(5, http["timeoutSeconds"]!.GetValue<int>());
        Assert.False(http["allowPrivateNetwork"]!.GetValue<bool>());
    }

    [Fact]
    public void Keeps_each_document_separate_when_asked()
    {
        var documents = JsonxParser.ParseAll("""
            { "a": 1 }
            { "a": 2 }
            """);

        Assert.Equal(2, documents.Count);
        Assert.Equal(1, documents[0]["a"]!.GetValue<int>());
    }

    [Fact]
    public void An_empty_file_is_an_empty_document()
    {
        Assert.Empty(JsonxParser.Parse("   \n // nothing here \n "));
    }

    [Fact]
    public void Rejects_a_top_level_value_that_is_not_an_object()
    {
        Assert.Throws<JsonxException>(() => JsonxParser.Parse("""["not", "an", "object"]"""));
    }

    [Fact]
    public void TryParse_reports_a_syntax_error_instead_of_throwing()
    {
        Assert.False(JsonxParser.TryParse("""{ "provider": }""", out _, out var error));
        Assert.NotNull(error);
    }
}
