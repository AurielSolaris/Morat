using Cherub.Core.Conversation;
using Cherub.Tools.Files;
using Cherub.Vfs;

namespace Cherub.Tools.Tests.Files;

public class FileGlobToolTests : IDisposable
{
    private readonly TempTree _tree = new();

    public void Dispose() => _tree.Dispose();

    private static ToolInvocation Call(string argumentsJson) =>
        ToolInvocation.FromJson("call-1", FileGlobTool.ToolName, argumentsJson);

    private FileGlobTool Tool(MeraglimOptions? options = null) => new(_tree.Scouts(options));

    [Fact]
    public void Declares_pattern_as_the_only_required_argument()
    {
        Assert.Equal("fs_glob", Tool().Schema.Name);
        Assert.Equal(["pattern"], Tool().Schema.Required);
    }

    [Fact]
    public async Task Lists_matching_paths_one_per_line()
    {
        _tree.Write("Program.cs", "x");
        _tree.Write("src/Other.cs", "x");
        _tree.Write("readme.md", "x");

        var outcome = await Tool().InvokeAsync(Call("""{ "pattern": "*.cs" }"""));

        Assert.False(outcome.IsError);
        Assert.Equal(
            ["/work/Program.cs", "/work/src/Other.cs"],
            outcome.Content.Split('\n', StringSplitOptions.TrimEntries).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task Searches_below_a_given_path()
    {
        _tree.Write("top.cs", "x");
        _tree.Write("src/inner.cs", "x");

        var outcome = await Tool().InvokeAsync(Call("""{ "pattern": "*.cs", "path": "/work/src" }"""));

        Assert.Equal("/work/src/inner.cs", outcome.Content);
    }

    [Fact]
    public async Task Says_so_when_nothing_matches()
    {
        var outcome = await Tool().InvokeAsync(Call("""{ "pattern": "*.zzz" }"""));

        Assert.False(outcome.IsError);
        Assert.Contains("No files match", outcome.Content);
    }

    [Fact]
    public async Task Says_when_the_answer_was_cut_short()
    {
        for (var i = 0; i < 5; i++)
        {
            _tree.Write($"file{i}.cs", "x");
        }

        var outcome = await Tool(new MeraglimOptions { MaxResults = 2 })
            .InvokeAsync(Call("""{ "pattern": "*.cs" }"""));

        // Without this the model reads two matches as the complete answer.
        Assert.Contains("stopped at 2 matches", outcome.Content);
    }

    [Fact]
    public async Task Requires_a_pattern()
    {
        var outcome = await Tool().InvokeAsync(Call("{}"));

        Assert.True(outcome.IsError);
        Assert.Contains("pattern", outcome.Content);
    }

    [Fact]
    public async Task Reports_a_bad_root_path_without_leaking_the_host_path()
    {
        var outcome = await Tool().InvokeAsync(Call("""{ "pattern": "*.cs", "path": "no-slash" }"""));

        Assert.True(outcome.IsError);
        Assert.DoesNotContain("C:", outcome.Content);
    }

    [Fact]
    public async Task Never_reports_a_host_path()
    {
        _tree.Write("a.cs", "x");

        var outcome = await Tool().InvokeAsync(Call("""{ "pattern": "*.cs" }"""));

        Assert.StartsWith("/work/", outcome.Content);
    }
}
