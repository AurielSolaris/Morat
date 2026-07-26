using Cherub.Core.Conversation;
using Cherub.Shomer;
using Cherub.Tools.Files;
using Cherub.Tools.Masoret;

namespace Cherub.Tools.Tests.Files;

public class FileEditToolTests
{
    private const string Path = "/work/a.txt";
    private const string Content = "alpha\nbeta\ngamma\n";

    private static ToolInvocation Call(string argumentsJson) =>
        ToolInvocation.FromJson("call-1", FileEditTool.ToolName, argumentsJson);

    private static ToolInvocation Edit(string expect, string replacement, string? siman = null, bool all = false) =>
        Call($$"""
            {
              "path": "{{Path}}",
              "siman": "{{siman ?? Siman.Of(Content)}}",
              "expect": "{{expect}}",
              "replacement": "{{replacement}}",
              "all": {{(all ? "true" : "false")}}
            }
            """);

    private static (FileEditTool Tool, FakeVirtualFileSystem Files) Seeded(string content = Content)
    {
        var files = new FakeVirtualFileSystem();
        files.Seed(Path, content);
        return (new FileEditTool(files), files);
    }

    [Fact]
    public void Declares_everything_but_all_as_required()
    {
        var (tool, _) = Seeded();

        Assert.Equal("fs_edit", tool.Schema.Name);
        Assert.Equal(["path", "siman", "expect", "replacement"], tool.Schema.Required);
    }

    [Fact]
    public async Task Writes_back_only_the_changed_region()
    {
        var (tool, files) = Seeded();

        var outcome = await tool.InvokeAsync(Edit("beta", "delta"));

        Assert.False(outcome.IsError);
        Assert.Equal((Path, "alpha\ndelta\ngamma\n"), Assert.Single(files.Writes));
    }

    [Fact]
    public async Task Reports_the_new_siman_so_a_second_edit_needs_no_re_read()
    {
        var (tool, _) = Seeded();

        var outcome = await tool.InvokeAsync(Edit("beta", "delta"));

        Assert.Contains(Siman.Of("alpha\ndelta\ngamma\n"), outcome.Content);
    }

    [Fact]
    public async Task Refuses_a_stale_siman_without_writing()
    {
        var (tool, files) = Seeded();

        var outcome = await tool.InvokeAsync(Edit("beta", "delta", siman: "deadbeef"));

        Assert.True(outcome.IsError);
        Assert.Empty(files.Writes);
    }

    [Fact]
    public async Task Refuses_an_anchor_that_is_not_there()
    {
        var (tool, files) = Seeded();

        var outcome = await tool.InvokeAsync(Edit("epsilon", "x"));

        Assert.True(outcome.IsError);
        Assert.Contains("does not appear", outcome.Content);
        Assert.Empty(files.Writes);
    }

    [Fact]
    public async Task Refuses_an_ambiguous_anchor()
    {
        var (tool, files) = Seeded("dup\nmid\ndup\n");

        var outcome = await tool.InvokeAsync(Edit("dup", "x", siman: Siman.Of("dup\nmid\ndup\n")));

        Assert.True(outcome.IsError);
        Assert.Contains("ambiguous", outcome.Content);
        Assert.Empty(files.Writes);
    }

    [Fact]
    public async Task Replaces_every_occurrence_when_all_is_set()
    {
        var (tool, files) = Seeded("dup\nmid\ndup\n");

        var outcome = await tool.InvokeAsync(
            Edit("dup", "x", siman: Siman.Of("dup\nmid\ndup\n"), all: true));

        Assert.False(outcome.IsError);
        Assert.Equal("x\nmid\nx\n", files.Writes[0].Content);
        Assert.Contains("2 replacements", outcome.Content);
    }

    [Fact]
    public async Task Says_replacement_singular_for_one_change()
    {
        var (tool, _) = Seeded();

        var outcome = await tool.InvokeAsync(Edit("beta", "delta"));

        Assert.Contains("1 replacement to", outcome.Content);
    }

    [Fact]
    public async Task Requires_the_full_set_of_arguments()
    {
        var (tool, files) = Seeded();

        var outcome = await tool.InvokeAsync(Call($$"""{ "path": "{{Path}}", "expect": "beta" }"""));

        Assert.True(outcome.IsError);
        Assert.Contains("siman", outcome.Content);
        Assert.Empty(files.Writes);
    }

    [Fact]
    public async Task Reports_a_missing_file_without_leaking_the_host_path()
    {
        var tool = new FileEditTool(new FakeVirtualFileSystem());

        var outcome = await tool.InvokeAsync(Edit("beta", "delta"));

        Assert.True(outcome.IsError);
        Assert.Contains(Path, outcome.Content);
    }

    [Fact]
    public void Describes_itself_to_the_watchman_as_a_mutating_call()
    {
        var (tool, _) = Seeded();

        var request = tool.Describe(Edit("beta", "delta"));

        Assert.NotNull(request);
        Assert.Equal(ToolRisk.Mutating, request.Risk);
        Assert.Equal(Path, request.Target);
    }

    [Fact]
    public void Previews_the_change_for_the_operator()
    {
        var (tool, _) = Seeded();

        var request = tool.Describe(Edit("beta", "delta"));

        Assert.Contains("- beta", request!.Preview);
        Assert.Contains("+ delta", request.Preview);
    }

    [Fact]
    public void Asks_for_no_consent_when_the_arguments_are_unusable()
    {
        var (tool, _) = Seeded();

        // The tool's own error message is better than anything the watchman could show.
        Assert.Null(tool.Describe(Call($$"""{ "path": "{{Path}}" }""")));
    }
}
