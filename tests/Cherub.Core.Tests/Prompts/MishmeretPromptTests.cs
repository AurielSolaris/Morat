using Cherub.Core.Prompts;

namespace Cherub.Core.Tests.Prompts;

public class MishmeretPromptTests
{
    [Theory]
    [InlineData("fs_glob")]
    [InlineData("fs_grep")]
    [InlineData("fs_edit")]
    [InlineData("fs_write")]
    [InlineData("siman")]
    public void Names_the_tools_and_the_revision_mark(string expected)
    {
        Assert.Contains(expected, MishmeretPrompt.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Tells_the_agent_to_search_before_reading_files_one_by_one()
    {
        Assert.Contains("before reading files one at a time", MishmeretPrompt.Text);
    }

    [Fact]
    public void Tells_the_agent_a_truncated_result_is_not_the_whole_answer()
    {
        Assert.Contains("truncated answer is not the whole answer", MishmeretPrompt.Text);
    }

    [Fact]
    public void Tells_the_agent_a_stale_siman_means_re_read_rather_than_retry()
    {
        Assert.Contains("read it again and re-anchor", MishmeretPrompt.Text);
    }

    [Fact]
    public void Tells_the_agent_to_add_context_rather_than_guess_at_an_ambiguous_anchor()
    {
        Assert.Contains("add context, not", MishmeretPrompt.Text);
    }

    [Fact]
    public void Forbids_using_a_whole_file_write_for_a_small_change()
    {
        Assert.Contains("Never use it to make", MishmeretPrompt.Text);
    }

    [Fact]
    public void Tells_the_agent_a_refusal_is_final()
    {
        // The behaviour that matters most: a model that reroutes around a denial has defeated
        // the entire permission model.
        Assert.Contains("A refusal is final", MishmeretPrompt.Text);
        Assert.Contains("do not work around it", MishmeretPrompt.Text);
    }

    [Fact]
    public void Tells_the_agent_its_writes_land_in_a_working_copy()
    {
        Assert.Contains("working copy of the project, not in the project itself", MishmeretPrompt.Text);
    }

    [Fact]
    public void Tells_the_agent_a_staged_change_is_not_lost()
    {
        // Otherwise the model writes a file, cannot see it on disk, and writes it again.
        Assert.Contains("it is staged, not lost", MishmeretPrompt.Text);
    }

    [Fact]
    public void Tells_the_agent_not_to_claim_the_work_is_live()
    {
        Assert.Contains("Do not tell", MishmeretPrompt.Text);
        Assert.Contains("the work is live", MishmeretPrompt.Text);
    }

    [Fact]
    public void Warns_that_a_shell_command_will_not_see_staged_changes()
    {
        Assert.Contains("will NOT see", MishmeretPrompt.Text);
    }

    [Fact]
    public void Tells_the_agent_silence_counts_as_refusal()
    {
        Assert.Contains("No answer counts as a refusal", MishmeretPrompt.Text);
    }

    [Fact]
    public void Append_keeps_both_prompts_verbatim()
    {
        var combined = MishmeretPrompt.Append("You are Morat.");

        Assert.StartsWith("You are Morat.", combined);
        Assert.Contains(MishmeretPrompt.Text, combined);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Append_without_a_base_is_the_guidance_alone(string prompt)
    {
        Assert.Equal(MishmeretPrompt.Text, MishmeretPrompt.Append(prompt));
    }
}
