using Cherub.Core.Prompts;

namespace Cherub.Core.Tests.Prompts;

public class GroundedAnswerPromptTests
{
    [Theory]
    [InlineData("Do I have enough information?")]
    [InlineData("Is the information from a trusted source?")]
    [InlineData("Can I verify the claim?")]
    [InlineData("uncertain")]
    [InlineData("decline")]
    public void States_the_four_checks(string expected)
    {
        Assert.Contains(expected, GroundedAnswerPrompt.Text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void For_prepends_the_persona_and_keeps_the_policy_verbatim()
    {
        var prompt = GroundedAnswerPrompt.For("You are Cherub.");

        Assert.StartsWith("You are Cherub.", prompt);
        Assert.Contains(GroundedAnswerPrompt.Text, prompt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void For_without_a_persona_is_the_policy_alone(string persona)
    {
        Assert.Equal(GroundedAnswerPrompt.Text, GroundedAnswerPrompt.For(persona));
    }
}
