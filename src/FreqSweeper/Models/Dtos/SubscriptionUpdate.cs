namespace FreqSweeper.Models.Dtos;

/// <summary>
/// An abstract update to a subscription. Specific updates with information
/// about the update inherit from this type.
/// </summary>
public abstract record SubscriptionUpdate
{
    /// <summary>
    /// The service increments a sequence number every time it mutates its
    /// collection. This sequence number is the value at the time this update
    /// occured. The next update should have a sequence number one greater.
    /// Used by the subscriber to check if it has gone out of sync.
    /// </summary>
    public required long SequenceNumber { get; init; }
}
