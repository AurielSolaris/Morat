using Anthropic;
using Anthropic.Models.Messages;
using Cherub.Anthropic.Auth;
using Cherub.Core.Abstractions;
using Cherub.Core.Agents;
using Cherub.Core.Conversation;

namespace Cherub.Anthropic;

/// <summary>Backs the agent loop with the Claude Messages API.</summary>
public sealed class AnthropicAgentModel : IAgentModel, IModelCatalog
{
    private readonly AnthropicClient _client;

    /// <summary>Injects a pre-built client — used by tests and callers that own construction.</summary>
    public AnthropicAgentModel(AnthropicClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    /// <summary>
    /// Builds the client under the settings' auth policy. In the default explicit mode a key
    /// is required; there is no silent fallback to ambient credentials.
    /// </summary>
    public AnthropicAgentModel(AnthropicClientSettings settings)
    {
        _client = AnthropicClientFactory.Create(settings);
    }

    public async Task<IReadOnlyList<ModelInfo>> ListModelsAsync(CancellationToken cancellationToken = default)
    {
        var page = await _client.Models.List(cancellationToken: cancellationToken);
        return [.. page.Items.Select(m => new ModelInfo(m.ID, m.DisplayName))];
    }

    public async Task<ModelTurn> CompleteAsync(
        AgentRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var options = request.Options;

        var parameters = new MessageCreateParams
        {
            Model = options.Model,
            MaxTokens = options.MaxTokens,
            Messages = AnthropicMessageMapper.ToMessageParams(request.Messages),
            OutputConfig = new OutputConfig { Effort = ToEffort(options.Effort) },
            // Null branches are typed explicitly: the SDK's implicit conversions reject an
            // untyped null (CS8604).
            Thinking = options.Thinking ? new ThinkingConfigAdaptive() : (ThinkingConfigParam?)null,
            System = string.IsNullOrWhiteSpace(options.SystemPrompt)
                ? (MessageCreateParamsSystem?)null
                : options.SystemPrompt,
            Tools = request.Tools.Count == 0 ? null : AnthropicToolMapper.ToToolUnions(request.Tools),
        };

        var message = await _client.Messages.Create(parameters, cancellationToken: cancellationToken);
        return AnthropicMessageMapper.ToModelTurn(message);
    }

    private static Effort ToEffort(ReasoningEffort effort) => effort switch
    {
        ReasoningEffort.Low => Effort.Low,
        ReasoningEffort.Medium => Effort.Medium,
        ReasoningEffort.High => Effort.High,
        ReasoningEffort.XHigh => Effort.Xhigh,
        ReasoningEffort.Max => Effort.Max,
        _ => Effort.High,
    };
}
