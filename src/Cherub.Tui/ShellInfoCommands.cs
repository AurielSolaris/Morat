using Cherub.Core.Agents;
using Cherub.Core.Conversation;

namespace Cherub.Tui;

/// <summary>The read-only shell commands — model, usage, help. Split from the loop to keep files one job.</summary>
internal static class ShellInfoCommands
{
    public static void Model(IAgentConsole console, Agent agent, string provider, IModelStore? store, string? argument)
    {
        if (string.IsNullOrWhiteSpace(argument))
        {
            console.Notice($"model: {provider}/{agent.Options.Model}");
            console.Notice("`/model <id>` switches · `/models [search]` lists what your provider offers.");
            return;
        }

        var model = argument.Trim();
        agent.UseModel(model);
        console.Notice($"model set to {provider}/{model}");

        if (store is null)
        {
            return;
        }

        try
        {
            store.Save(model);
            console.Notice("saved to config.cfg (provider unchanged).");
        }
        catch (Exception ex)
        {
            // The in-memory switch already took effect; only persistence failed.
            console.Error($"couldn't save to config.cfg: {ex.Message} (the change applies to this session only)");
        }
    }

    public static void Usage(IAgentConsole console, int turns, TokenUsage usage)
    {
        if (turns == 0)
        {
            console.Notice("usage: no requests yet this session.");
            return;
        }

        if (usage.IsEmpty)
        {
            console.Notice($"usage: {turns} request(s); this provider did not report token counts.");
            return;
        }

        var cost = usage.Cost is { } c ? $", cost {c:0.######}" : string.Empty;
        console.Notice(
            $"usage this session ({turns} request(s)): "
            + $"{usage.InputTokens} in + {usage.OutputTokens} out "
            + $"= {usage.TotalTokens} tokens{cost}");
    }

    public static void Help(IAgentConsole console)
    {
        console.Notice("commands:");
        console.Notice("  /model [id]      show or switch the model");
        console.Notice("  /models [search] list the models your provider offers");
        console.Notice("  /list            list saved conversations");
        console.Notice("  /resume <id>     reopen a saved conversation (a unique prefix works)");
        console.Notice("  /diff [path]     review what the agent changed in the working copy");
        console.Notice("  /accept [path]   apply the working copy to the real project");
        console.Notice("  /reject [path]   discard the working copy without touching the project");
        console.Notice("  /changes         what the agent has changed on disk this session");
        console.Notice("  /undo [number]   take back the last change, or a numbered one");
        console.Notice("  /usage           token usage so far this session");
        console.Notice("  /reset           clear the transcript and start a new conversation");
        console.Notice("  /help            this list");
        console.Notice("  /exit            quit");
    }
}
