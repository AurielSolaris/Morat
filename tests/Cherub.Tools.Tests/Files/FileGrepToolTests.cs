using Cherub.Core.Conversation;
using Cherub.Tools.Files;
using Cherub.Vfs;

namespace Cherub.Tools.Tests.Files;

public class FileGrepToolTests : IDisposable
{
    private readonly TempTree _tree = new();

    public void Dispose() => _tree.Dispose();

    private static ToolInvocation Call(string argumentsJson) =>
        ToolInvocation.FromJson("call-1", FileGrepTool.ToolName, argumentsJson);

    private FileGrepTool Tool(MeraglimOptions? options = null) => new(_tree.Scouts(options));

    [Fact]
    public void Declares_pattern_as_the_only_required_argument()
    {
        Assert.Equal("fs_grep", Tool().Schema.Name);
        Assert.Equal(["pattern"], Tool().Schema.Required);
    }

    [Fact]
    public async Task Reports_matches_as_path_line_and_text()
    {
        _tree.Write("a.txt", "alpha\nbeta\ngamma\n");

        var outcome = await Tool().InvokeAsync(Call("""{ "pattern": "beta" }"""));

        Assert.False(outcome.IsError);
        Assert.Equal("/work/a.txt:2: beta", outcome.Content);
    }

    [Fact]
    public async Task Restricts_the_search_to_a_glob()
    {
        _tree.Write("a.cs", "needle\n");
        _tree.Write("b.md", "needle\n");

        var outcome = await Tool().InvokeAsync(Call("""{ "pattern": "needle", "files": "*.cs" }"""));

        Assert.Equal("/work/a.cs:1: needle", outcome.Content);
    }

    [Fact]
    public async Task Searches_below_a_given_path()
    {
        _tree.Write("top.txt", "needle\n");
        _tree.Write("src/inner.txt", "needle\n");

        var outcome = await Tool().InvokeAsync(Call("""{ "pattern": "needle", "path": "/work/src" }"""));

        Assert.Equal("/work/src/inner.txt:1: needle", outcome.Content);
    }

    [Fact]
    public async Task Folds_case_when_asked_to()
    {
        _tree.Write("a.txt", "Beta\n");

        var outcome = await Tool().InvokeAsync(Call("""{ "pattern": "beta", "ignoreCase": true }"""));

        Assert.Contains("Beta", outcome.Content);
    }

    [Fact]
    public async Task Respects_case_by_default()
    {
        _tree.Write("a.txt", "Beta\n");

        var outcome = await Tool().InvokeAsync(Call("""{ "pattern": "beta" }"""));

        Assert.Contains("No matches", outcome.Content);
    }

    [Fact]
    public async Task Says_how_many_files_it_searched_when_nothing_matched()
    {
        _tree.Write("a.txt", "alpha\n");

        var outcome = await Tool().InvokeAsync(Call("""{ "pattern": "zzz" }"""));

        Assert.False(outcome.IsError);
        Assert.Contains("1 file(s) searched", outcome.Content);
    }

    [Fact]
    public async Task Says_when_the_answer_was_cut_short()
    {
        _tree.Write("a.txt", string.Join('\n', Enumerable.Repeat("needle", 10)));

        var outcome = await Tool(new MeraglimOptions { MaxResults = 3 })
            .InvokeAsync(Call("""{ "pattern": "needle" }"""));

        Assert.Contains("stopped at 3 matches", outcome.Content);
    }

    [Fact]
    public async Task Requires_a_pattern()
    {
        var outcome = await Tool().InvokeAsync(Call("{}"));

        Assert.True(outcome.IsError);
        Assert.Contains("pattern", outcome.Content);
    }

    [Fact]
    public async Task Reports_a_malformed_expression_as_the_model_s_mistake()
    {
        var outcome = await Tool().InvokeAsync(Call("""{ "pattern": "(unclosed" }"""));

        Assert.True(outcome.IsError);
        Assert.Contains("not a usable expression", outcome.Content);
    }

    [Fact]
    public async Task Never_reports_a_host_path()
    {
        _tree.Write("a.txt", "needle\n");

        var outcome = await Tool().InvokeAsync(Call("""{ "pattern": "needle" }"""));

        Assert.StartsWith("/work/", outcome.Content);
    }
}
