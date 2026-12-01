using Grpc.Core;

namespace Sprechen.Tests.TestDoubles;

internal sealed class SequenceAsyncStreamReader<T> : IAsyncStreamReader<T>
{
    private readonly IReadOnlyList<T> _items;
    private readonly Exception? _exceptionAfterItems;
    private readonly bool _respectCancellation;
    private int _index;
    private bool _exceptionThrown;

    private SequenceAsyncStreamReader(
        IReadOnlyList<T> items,
        Exception? exceptionAfterItems,
        bool respectCancellation)
    {
        _items = items ?? throw new ArgumentNullException(nameof(items));
        _exceptionAfterItems = exceptionAfterItems;
        _respectCancellation = respectCancellation;
    }

    internal static SequenceAsyncStreamReader<T> RespectingCancellation(
        IReadOnlyList<T> items,
        Exception? exceptionAfterItems = null) =>
        new(items, exceptionAfterItems, respectCancellation: true);

    internal static SequenceAsyncStreamReader<T> IgnoringCancellation(
        IReadOnlyList<T> items,
        Exception? exceptionAfterItems = null) =>
        new(items, exceptionAfterItems, respectCancellation: false);

    public T Current { get; private set; } = default!;

    public Task<bool> MoveNext(CancellationToken cancellationToken)
    {
        if (_respectCancellation)
        {
            cancellationToken.ThrowIfCancellationRequested();
        }

        if (_index < _items.Count)
        {
            Current = _items[_index];
            _index++;
            return Task.FromResult(true);
        }

        if (_exceptionAfterItems is not null && !_exceptionThrown)
        {
            _exceptionThrown = true;
            throw _exceptionAfterItems;
        }

        return Task.FromResult(false);
    }
}
