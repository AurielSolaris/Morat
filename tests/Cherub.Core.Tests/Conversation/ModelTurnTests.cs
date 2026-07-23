using Cherub.Core.Conversation;

namespace Cherub.Core.Tests.Conversation;

public class ModelTurnTests
{
    [Fact]
    public void A_text_turn_requests_no_tools()
    {
        var turn = ModelTurn.OfText("all done");

        Assert.False(turn.RequestsTools);
        Assert.Equal("end_turn", turn.StopReason);
    }

    [Fact]
    public void A_tool_turn_requests_tools()
    {
        var turn = ModelTurn.OfToolCalls(ToolInvocation.FromJson("c1", "echo", "{}"));

        Assert.True(turn.RequestsTools);
        Assert.Equal("tool_use", turn.StopReason);
        Assert.Null(turn.Text);
    }

    [Fact]
    public void Invocation_reads_string_arguments()
    {
        var invocation = ToolInvocation.FromJson("c1", "fetch", """{"url":"https://example.com","depth":2}""");

        Assert.Equal("https://example.com", invocation.GetString("url"));
        Assert.Equal("2", invocation.GetString("depth"));
        Assert.Null(invocation.GetString("absent"));
    }

    [Fact]
    public void Invocation_binds_arguments_to_a_type()
    {
        var invocation = ToolInvocation.FromJson("c1", "fetch", """{"url":"https://example.com"}""");

        var bound = invocation.Bind<Dictionary<string, string>>();

        Assert.Equal("https://example.com", bound!["url"]);
    }
}
