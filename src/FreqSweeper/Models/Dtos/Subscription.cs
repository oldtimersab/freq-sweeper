using System.ComponentModel;

namespace FreqSweeper.Models.Dtos;

/// <summary>
/// Represents a subscription to updates for a mutable collection managed by a
/// service. The subscription consist of a snapshot of the state of the
/// collection at the time the subscription was made, as well as an asynchronous
/// stream of future updates to the collection.
/// </summary>
/// <typeparam name="TItem">The item type of the collection.</typeparam>
public sealed class Subscription<TItem> : IAsyncDisposable
{
    readonly Func<ValueTask> _disposeAsync;

    int _disposed;

    /// <summary>
    /// An immutable snapshot of the collection at the time this subscription
    /// was made.
    /// </summary>
    public Snapshot<TItem> Snapshot { get; }

    /// <summary>
    /// A stream of future updates to the collection.
    /// Specific updates inherit from <see cref="SubscriptionUpdate"/>.
    /// </summary>
    public IAsyncEnumerable<SubscriptionUpdate> Updates { get; }

    public Subscription(
        Snapshot<TItem> snapshot,
        IAsyncEnumerable<SubscriptionUpdate> updates,
        Func<ValueTask> disposeAsync)
    {
        _disposeAsync = disposeAsync;
        Snapshot = snapshot;
        Updates = updates;
    }

    public ValueTask DisposeAsync() =>
        Interlocked.Exchange(ref _disposed, 1) == 0
            ? _disposeAsync()
            : ValueTask.CompletedTask;
}
