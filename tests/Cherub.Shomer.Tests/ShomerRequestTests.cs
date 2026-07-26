namespace Cherub.Shomer.Tests;

public class ShomerRequestTests
{
    [Fact]
    public void Files_a_grant_under_the_tool_name_by_default()
    {
        var request = new ShomerRequest("fs_write", ToolRisk.Mutating, "/work/a.txt");

        Assert.Equal("fs_write", request.Key);
    }

    [Fact]
    public void Honours_a_narrower_grant_key()
    {
        var request = new ShomerRequest("shell_run", ToolRisk.Executing, "git status", GrantKey: "shell_run:git");

        Assert.Equal("shell_run:git", request.Key);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Falls_back_to_the_tool_name_when_the_key_is_blank(string? key)
    {
        var request = new ShomerRequest("fs_write", ToolRisk.Mutating, "/work/a.txt", GrantKey: key);

        Assert.Equal("fs_write", request.Key);
    }
}
