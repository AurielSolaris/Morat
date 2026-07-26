using Cherub.Core.Conversation;
using Cherub.Tools.Files;
using Cherub.Tools.Masoret;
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
    public async Task Returns_the_file_contents_first()
    {
        var files = new FakeVirtualFileSystem();
        files.Seed("/work/notes.txt", "hello");
        var tool = new FileReadTool(files);

        var outcome = await tool.InvokeAsync(Call("""{ "path": "/work/notes.txt" }"""));

        Assert.False(outcome.IsError);
        Assert.StartsWith("hello", outcome.Content);
    }

    [Fact]
    public async Task Reports_the_siman_of_the_content_alone()
    {
        var files = new FakeVirtualFileSystem();
        files.Seed("/work/notes.txt", "hello");

        var outcome = await new FileReadTool(files).InvokeAsync(Call("""{ "path": "/work/notes.txt" }"""));

        // The mark must cover the file and not the footer, or nothing could ever quote it back.
        Assert.Contains($"siman {Siman.Of("hello")}", outcome.Content);
    }

    [Fact]
    public async Task Names_the_path_in_the_footer()
    {
        var files = new FakeVirtualFileSystem();
        files.Seed("/work/notes.txt", "hello");

        var outcome = await new FileReadTool(files).InvokeAsync(Call("""{ "path": "/work/notes.txt" }"""));

        Assert.Contains("/work/notes.txt", outcome.Content.Split('\n')[^1]);
    }

    [Fact]
    public async Task Marks_an_empty_file_too()
    {
        var files = new FakeVirtualFileSystem();
        files.Seed("/work/empty.txt", string.Empty);

        var outcome = await new FileReadTool(files).InvokeAsync(Call("""{ "path": "/work/empty.txt" }"""));

        Assert.Contains($"siman {Siman.Of(string.Empty)}", outcome.Content);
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
