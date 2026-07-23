namespace Cherub.Tui;

/// <summary>A one-line view of a saved conversation, for the <c>/list</c> command.</summary>
public sealed record ConversationSummary(string Id, DateTimeOffset Updated, string Title, int MessageCount);
