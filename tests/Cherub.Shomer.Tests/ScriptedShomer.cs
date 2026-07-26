namespace Cherub.Shomer.Tests;

/// <summary>An <see cref="IShomer"/> that answers from a queue and remembers what it was asked.</summary>
internal sealed class ScriptedShomer : IShomer
{
    private readonly Queue<ShomerVerdict> _answers;

    public ScriptedShomer(params ShomerVerdict[] answers) => _answers = new Queue<ShomerVerdict>(answers);

    public List<ShomerRequest> Asked { get; } = [];

    public Task<ShomerVerdict> AskAsync(
        ShomerRequest request,
        CancellationToken cancellationToken = default)
    {
        Asked.Add(request);

        // Running dry means the tool asked more often than the test expected — surface that as a
        // failure rather than silently answering.
        return Task.FromResult(_answers.Dequeue());
    }
}
