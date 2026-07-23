using Cherub.Core.Abstractions;
using Cherub.Core.Conversation;

namespace Cherub.Core.Agents;

/// <summary>
/// The agent loop: ask the model, run whatever tools it asks for, feed the results back,
/// repeat until it stops calling tools or the iteration budget runs out.
/// </summary>
public sealed class Agent
{
    private readonly IAgentModel _model;
    private readonly IToolRegistry _tools;

    public Agent(IAgentModel model, IToolRegistry tools, AgentOptions? options = null)
    {
        _model = model ?? throw new ArgumentNullException(nameof(model));
        _tools = tools ?? throw new ArgumentNullException(nameof(tools));
        Options = options ?? new AgentOptions();
    }

    public AgentOptions Options { get; private set; }

    /// <summary>The backend, exposed so the shell can reach optional capabilities (e.g. IModelCatalog).</summary>
    public IAgentModel Model => _model;

    /// <summary>Switches the model used for subsequent turns (the `/model` command).</summary>
    public void UseModel(string model) => Options = Options with { Model = model };

    public Task<AgentResult> RunAsync(string prompt, CancellationToken cancellationToken = default) =>
        ContinueAsync([AgentMessage.FromUser(prompt)], cancellationToken);

    public async Task<AgentResult> ContinueAsync(
        IEnumerable<AgentMessage> transcript,
        CancellationToken cancellationToken = default)
    {
        var messages = new List<AgentMessage>(transcript);
        var usage = TokenUsage.Zero;

        for (var iteration = 1; iteration <= Options.MaxIterations; iteration++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Snapshot: handing the live list across the boundary would let a backend
            // observe later mutations, and makes any retained request read as the wrong turn.
            var turn = await _model.CompleteAsync(
                new AgentRequest([.. messages], _tools.Schemas, Options),
                cancellationToken);

            usage = usage.Add(turn.Usage);
            messages.Add(AgentMessage.FromAssistant(turn));

            if (!turn.RequestsTools)
            {
                return new AgentResult(turn.Text ?? string.Empty, messages, iteration, AgentStopReason.Completed, usage);
            }

            // One result per call, all in a single message: splitting them teaches the
            // model to stop making parallel calls.
            var outcomes = new List<ToolOutcome>(turn.ToolCalls.Count);
            foreach (var call in turn.ToolCalls)
            {
                outcomes.Add(await ExecuteAsync(call, cancellationToken));
            }

            messages.Add(AgentMessage.FromToolResults(outcomes));
        }

        return new AgentResult(
            LastText(messages), messages, Options.MaxIterations, AgentStopReason.IterationLimit, usage);
    }

    private async Task<ToolOutcome> ExecuteAsync(ToolInvocation call, CancellationToken cancellationToken)
    {
        if (!_tools.TryGet(call.Name, out var tool))
        {
            return ToolOutcome.Error(call.Id, $"Unknown tool '{call.Name}'.");
        }

        try
        {
            return await tool.InvokeAsync(call, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            return ToolOutcome.Error(call.Id, $"{ex.GetType().Name}: {ex.Message}");
        }
    }

    private static string LastText(List<AgentMessage> messages)
    {
        for (var i = messages.Count - 1; i >= 0; i--)
        {
            if (messages[i].Role == MessageRole.Assistant && !string.IsNullOrEmpty(messages[i].Text))
            {
                return messages[i].Text!;
            }
        }

        return string.Empty;
    }
}
