namespace Cherub.Core.Agents;

public enum AgentStopReason
{
    /// <summary>The model finished its turn without asking for another tool.</summary>
    Completed,

    /// <summary>The loop hit <see cref="AgentOptions.MaxIterations"/> while still calling tools.</summary>
    IterationLimit,
}
