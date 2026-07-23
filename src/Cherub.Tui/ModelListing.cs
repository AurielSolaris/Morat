using System.Globalization;
using Cherub.Core.Abstractions;
using Cherub.Core.Agents;

namespace Cherub.Tui;

/// <summary>Renders the <c>/models</c> listing. Split out of the shell to keep each file one job.</summary>
internal static class ModelListing
{
    private const int Cap = 40;

    public static async Task ShowAsync(
        IAgentConsole console,
        Agent agent,
        string provider,
        string? query,
        CancellationToken cancellationToken)
    {
        if (agent.Model is not IModelCatalog catalog)
        {
            console.Notice($"Listing models isn't supported for the {provider} provider. Use `/model <id>`.");
            return;
        }

        try
        {
            var models = await console.WhileWorkingAsync(
                "fetching models",
                () => catalog.ListModelsAsync(cancellationToken));

            var matched = models
                .Where(m => Matches(m, query))
                .OrderBy(m => m.Id, StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (matched.Count == 0)
            {
                console.Notice(query is null ? "no models returned." : $"no models match '{query}'.");
                return;
            }

            foreach (var model in matched.Take(Cap))
            {
                console.Notice(Format(model));
            }

            if (matched.Count > Cap)
            {
                console.Notice($"... and {matched.Count - Cap} more. Narrow it with `/models <search>`.");
            }

            console.Notice("Switch with `/model <id>`.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            console.Error($"could not list models: {ex.Message}");
        }
    }

    private static bool Matches(ModelInfo model, string? query) =>
        string.IsNullOrWhiteSpace(query)
        || model.Id.Contains(query, StringComparison.OrdinalIgnoreCase)
        || (model.Name?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false);

    private static string Format(ModelInfo model)
    {
        var text = model.Id;
        if (model.ContextLength is { } ctx)
        {
            text += $"  ctx {ctx:N0}";
        }

        if (model.PromptPricePerMillion is { } inPrice && model.CompletionPricePerMillion is { } outPrice)
        {
            text += string.Format(CultureInfo.InvariantCulture, "  ${0:0.##}/M in, ${1:0.##}/M out", inPrice, outPrice);
        }

        return text;
    }
}
