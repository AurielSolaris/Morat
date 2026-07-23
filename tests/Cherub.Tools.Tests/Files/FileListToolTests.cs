using Cherub.Core.Conversation;
using Cherub.Tools.Files;
using Cherub.Vfs;

namespace Cherub.Tools.Tests.Files;

public class FileListToolTests
{
    private static ToolInvocation Call(string argumentsJson) =>
        ToolInvocation.FromJson("call-1", FileListTool.ToolName, argumentsJson);

    [Fact]
    public void Declares_no_required_arguments()
    {
        var tool = new FileListTool(new FakeVirtualFileSystem());

        Assert.Equal("fs_list", tool.Schema.Name);
        Assert.Empty(tool.Schema.Required);
    }

    [Fact]
    public async Task Renders_files_and_directories_in_virtual_terms()
    {
        var files = new FakeVirtualFileSystem
        {
            Listing =
            [
                new VfsEntry(VirtualPath.Parse("/work/src"), true, 0),
                new VfsEntry(VirtualPath.Parse("/work/readme.md"), false, 42),
            ],
        };
        var tool = new FileListTool(files);

        var outcome = await tool.InvokeAsync(Call("""{ "path": "/work" }"""));

        Assert.False(outcome.IsError);
        Assert.Contains("[dir]  /work/src", outcome.Content);
        Assert.Contains("[file] /work/readme.md (42 bytes)", outcome.Content);
    }

    [Fact]
    public async Task Defaults_to_the_root_when_no_path_is_given()
    {
        var files = new FakeVirtualFileSystem
        {
            Listing = [new VfsEntry(VirtualPath.Parse("/work"), true, 0)],
        };
        var tool = new FileListTool(files);

        var outcome = await tool.InvokeAsync(Call("{}"));

        Assert.False(outcome.IsError);
        Assert.Contains("/work", outcome.Content);
    }

    [Fact]
    public void Renders_an_empty_directory_plainly()
    {
        Assert.Equal("/work is empty.", FileListTool.Render("/work", []));
    }
}
