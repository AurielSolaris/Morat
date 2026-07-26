namespace Cherub.Shomer;

/// <summary>
/// What the watchman is being asked to permit: which tool, how far it reaches, what it touches,
/// and the text the operator should read before answering.
/// </summary>
/// <param name="ToolName">The model-facing tool id, so the prompt names what the agent named.</param>
/// <param name="Risk">Classification driving whether consent is needed at all.</param>
/// <param name="Target">The one-line subject — a virtual path, a command line.</param>
/// <param name="Preview">
/// The body the operator reads: a diff, the full command, the bytes about to land. Untrusted
/// text — it comes from the model, so escape it before rendering.
/// </param>
/// <param name="GrantKey">Overrides the granularity of an "always allow"; see <see cref="Key"/>.</param>
public sealed record ShomerRequest(
    string ToolName,
    ToolRisk Risk,
    string Target,
    string? Preview = null,
    string? GrantKey = null)
{
    /// <summary>
    /// The key a standing "always allow" is filed under. Tools choose the granularity, because
    /// only the tool knows what a safe blanket answer looks like: a file tool is content to be
    /// trusted by name, while shell execution narrows the key to the program being run so one
    /// yes to <c>git status</c> cannot authorise every future command.
    /// </summary>
    public string Key => string.IsNullOrWhiteSpace(GrantKey) ? ToolName : GrantKey;
}
