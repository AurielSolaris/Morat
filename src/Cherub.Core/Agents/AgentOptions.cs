namespace Cherub.Core.Agents;

/// <summary>Tuning knobs for a run. Defaults target the latest Opus model with adaptive thinking.</summary>
public sealed record AgentOptions
{
    public const string DefaultModel = "claude-opus-4-8";

    public string Model { get; init; } = DefaultModel;

    public string? SystemPrompt { get; init; }

    public int MaxTokens { get; init; } = 16_000;

    /// <summary>Upper bound on model round trips per run, so a tool-call cycle can't spin forever.</summary>
    public int MaxIterations { get; init; } = 12;

    public ReasoningEffort Effort { get; init; } = ReasoningEffort.High;

    /// <summary>Adaptive thinking. Leave on unless latency matters more than quality.</summary>
    public bool Thinking { get; init; } = true;
}
