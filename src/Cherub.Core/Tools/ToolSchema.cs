namespace Cherub.Core.Tools;

/// <summary>
/// Provider-neutral tool declaration. <paramref name="PropertiesJson"/> is the JSON object
/// that forms the <c>properties</c> node of the tool's input schema.
/// </summary>
public sealed record ToolSchema(
    string Name,
    string Description,
    string PropertiesJson,
    IReadOnlyList<string> Required)
{
    public const string NoProperties = "{}";

    public static ToolSchema Create(
        string name,
        string description,
        string propertiesJson = NoProperties,
        params string[] required) =>
        new(name, description, propertiesJson, required);
}
