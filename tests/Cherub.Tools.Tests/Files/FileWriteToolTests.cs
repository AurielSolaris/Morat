using Cherub.Core.Conversation;
using Cherub.Tools.Files;

namespace Cherub.Tools.Tests.Files;

public class FileWriteToolTests
{
    private static ToolInvocation Call(string argumentsJson) =>
        ToolInvocation.FromJson("call-1", FileWriteTool.ToolName, argumentsJson);

    [Fact]
    public void Declares_path_and_content_as_required()
    {
        var tool = new FileWriteTool(new FakeVirtualFileSystem());

        Assert.Equal("fs_write", tool.Schema.Name);
        Assert.Equal(["path", "content"], tool.Schema.Required);
    }

    [Fact]
    public async Task Writes_the_content_and_confirms()
    {
        var files = new FakeVirtualFileSystem();
        var tool = new FileWriteTool(files);

        var outcome = await tool.InvokeAsync(Call("""{ "path": "/work/out.txt", "content": "body" }"""));

        Assert.False(outcome.IsError);
        Assert.Equal(("/work/out.txt", "body"), Assert.Single(files.Writes));
        Assert.Contains("/work/out.txt", outcome.Content);
    }

    [Fact]
    public async Task Requires_content()
    {
        var tool = new FileWriteTool(new FakeVirtualFileSystem());

        var outcome = await tool.InvokeAsync(Call("""{ "path": "/work/out.txt" }"""));

        Assert.True(outcome.IsError);
        Assert.Contains("content", outcome.Content);
    }
}
