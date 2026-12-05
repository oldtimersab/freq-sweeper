using FreqSweeper.Models.Enums;

namespace FreqSweeper.Models.Dtos;

/// <summary>
/// Describes the real-time state of an instrument managed by the server.
/// </summary>
public sealed record InstrumentState
{
    /// <summary>
    /// The underlying instrument of this real-time state.
    /// </summary>
    public required InstrumentDto Instrument { get; init; }

    /// <summary>
    /// Enum that tells the real-time status of this instrument.
    /// </summary>
    public required InstrumentStatus Status { get; init; }

    /// <summary>
    /// A possible ongoing measurement on this instrument. Not null if
    /// <see cref="Status"/> is set to in use.
    /// </summary>
    public OngoingMeasurementState? OngoingMeasurement { get; init; }
}
