namespace FreqSweeper.Models.Dtos;

/// <summary>
/// Describes a snapshot in time of the state of instruments managed by the
/// server.
/// </summary>
public sealed record InstrumentStateSnapshot
{
    /// <summary>
    /// The server increments an internal sequence number for every instrument
    /// state update. This sequence number is the sequence number of the latest
    /// state update when this snapshot was taken. Used by the subscriber to
    /// check if it has gone out of sync. The state update following this
    /// snapshot should be this sequence number + 1.
    /// </summary>
    public required long SequenceNumber { get; init; }

    /// <summary>
    /// The instrument state of every instrument managed by the server at the
    /// point this snapshot was taken.
    /// </summary>
    public required IReadOnlyList<InstrumentState> Instruments { get; init; }
}
