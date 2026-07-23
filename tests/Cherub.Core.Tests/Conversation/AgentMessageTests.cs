using Cherub.Core.Conversation;

namespace Cherub.Core.Tests.Conversation;

public class AgentMessageTests
{
    [Fact]
    public void FromUser_builds_a_user_turn()
    {
        var message = AgentMessage.FromUser("hi");

        Assert.Equal(MessageRole.User, message.Role);
        Assert.Equal("hi", message.Text);
        Assert.Empty(message.ToolCalls);
        Assert.Empty(message.ToolResults);
    }

    [Fact]
    public void FromAssistant_carries_the_turn_text_and_tool_calls()
    {
        var call = ToolInvocation.FromJson("c1", "echo", "{}");
        var message = AgentMessage.FromAssistant(new ModelTurn("thinking out loud", [call]));

        Assert.Equal(MessageRole.Assistant, message.Role);
        Assert.Equal("thinking out loud", message.Text);
        Assert.Same(call, Assert.Single(message.ToolCalls));
    }

    [Fact]
    public void FromToolResults_is_a_user_turn()
    {
        var message = AgentMessage.FromToolResults([ToolOutcome.Ok("c1", "result")]);

        Assert.Equal(MessageRole.User, message.Role);
        Assert.Null(message.Text);
        Assert.Single(message.ToolResults);
    }

    [Fact]
    public void IsEmpty_only_when_nothing_is_carried()
    {
        Assert.True(AgentMessage.FromUser(string.Empty).IsEmpty);
        Assert.False(AgentMessage.FromUser("x").IsEmpty);
        Assert.False(AgentMessage.FromToolResults([ToolOutcome.Ok("c1", "r")]).IsEmpty);
    }
}
