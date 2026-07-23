namespace Cherub.Core.Agents;

/// <summary>A model a provider offers, as surfaced by the `/models` command. Only Id is required.</summary>
public sealed record ModelInfo(
    string Id,
    string? Name = null,
    int? ContextLength = null,
    decimal? PromptPricePerMillion = null,
    decimal? CompletionPricePerMillion = null);
