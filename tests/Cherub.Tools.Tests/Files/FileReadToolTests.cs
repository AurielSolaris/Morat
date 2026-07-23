using Cherub.Core.Conversation;
using Cherub.Tools.Files;
using Cherub.Vfs;

namespace Cherub.Tools.Tests.Files;

public class FileReadToolTests
{
    private static ToolInvocation Call(string argumentsJson) =>
        ToolInvocation.FromJson("call-1", FileReadTool.ToolName, argumentsJson);

    [Fact]
    public void Declares_path_as_the_only_required_argument()
    {
        var tool = new FileReadTool(new FakeVirtualFileSystem());

        Assert.Equal("fs_read", tool.Schema.Name);
        Assert.Equal(["path"], tool.Schema.Required);
    }

    [Fact]
    public async Task Returns_the_file_contents()
    {
        var files = new FakeVirtualFileSystem();
        files.Seed("/work/notes.txt", "hello");
        var tool = new FileReadTool(files);

        var outcome = await tool.InvokeAsync(Call("""{ "path": "/work/notes.txt" }"""));

        Assert.False(outcome.IsError);
        Assert.Equal("hello", outcome.Content);
    }

    [Fact]
    public async Task Requires_a_path()
    {
        var tool = new FileReadTool(new FakeVirtualFileSystem());

        var outcome = await tool.InvokeAsync(Call("{}"));

        Assert.True(outcome.IsError);
        Assert.Contains("path", outcome.Content);
    }

    [Fact]
    public async Task Reports_a_vfs_error_verbatim()
    {
        var tool = new FileReadTool(new FakeVirtualFileSystem());

        var outcome = await tool.InvokeAsync(Call("""{ "path": "/work/missing.txt" }"""));

        Assert.True(outcome.IsError);
        Assert.Contains("/work/missing.txt", outcome.Content);
    }

    [Fact]
    public async Task An_io_error_is_reported_without_leaking_the_host_path()
    {
        var files = new FakeVirtualFileSystem
        {
            OnRead = _ => new IOException(@"The process cannot access C:\Users\real\secret.txt"),
        };
        var tool = new FileReadTool(files);

        var outcome = await tool.InvokeAsync(Call("""{ "path": "/work/x.txt" }"""));

        Assert.True(outcome.IsError);
        Assert.DoesNotContain("C:", outcome.Content);
        Assert.DoesNotContain("secret", outcome.Content);
    }
}
