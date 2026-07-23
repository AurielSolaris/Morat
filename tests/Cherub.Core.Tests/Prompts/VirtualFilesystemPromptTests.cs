using Cherub.Core.Prompts;

namespace Cherub.Core.Tests.Prompts;

public class VirtualFilesystemPromptTests
{
    [Theory]
    [InlineData("fs_list")]
    [InlineData("fs_read")]
    [InlineData("fs_write")]
    [InlineData("/mount/dir/file")]
    [InlineData("hidden from you on purpose")]
    public void Names_the_tools_and_the_path_scheme(string expected)
    {
        Assert.Contains(expected, VirtualFilesystemPrompt.Text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Tells_the_agent_not_to_expect_a_host_path()
    {
        Assert.Contains("Never ask for a host path", VirtualFilesystemPrompt.Text);
    }

    [Fact]
    public void Tells_the_agent_to_discover_mounts_by_listing_root()
    {
        Assert.Contains("fs_list on \"/\"", VirtualFilesystemPrompt.Text);
    }

    [Fact]
    public void Append_keeps_both_prompts_verbatim()
    {
        var combined = VirtualFilesystemPrompt.Append("You are Cherub.");

        Assert.StartsWith("You are Cherub.", combined);
        Assert.Contains(VirtualFilesystemPrompt.Text, combined);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Append_without_a_base_is_the_guidance_alone(string prompt)
    {
        Assert.Equal(VirtualFilesystemPrompt.Text, VirtualFilesystemPrompt.Append(prompt));
    }
}
