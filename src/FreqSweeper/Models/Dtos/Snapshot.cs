namespace FreqSweeper.Models.Dtos;

/// <summary>
/// An immutable snapshot in time of a mutable collection managed by a service.
/// </summary>
/// <typeparam name="TItem">The item type of the collection.</typeparam>
public sealed record Snapshot<TItem>
{
    /// <summary>
    /// The service increments a sequence number every time it mutates its
    /// collection. This sequence number is the value at the time this snapshot
    /// was taken. The next mutation should have a sequence number one greater.
    /// Used by the subscriber to check if it has gone out of sync.
    /// </summary>
    public required long SequenceNumber { get; init; }

    /// <summary>
    /// An immutable copy of the collection at the time this snapshot was taken.
    /// </summary>
    public required IReadOnlyList<TItem> Items { get; init; }
}
