using FreqSweeper.Models.Enums;

namespace FreqSweeper.Models.Dtos;

/// <summary>
/// Describes the real-time state of a currently ongoing measurement being
/// performed on an instrument.
/// </summary>
public sealed record OngoingMeasurementState
{
    /// <summary>
    /// The generated ID for the ongoing measurement. Can be used to cancel the
    /// measurement or navigate to its real time results page.
    /// </summary>
    public required Guid MeasurementId { get; init; }

    /// <summary>
    /// The type of measurement ongoing measurement (i.e. frequency sweep).
    /// </summary>
    public required MeasurementKind Kind { get; init; }

    /// <summary>
    /// The ID of the user that started this ongoing measurement.
    /// </summary>
    public required Guid UserId { get; init; }

    /// <summary>
    /// The name of the user that started this ongoing measurement.
    /// </summary>
    public required string UserName { get; init; }

    /// <summary>
    /// A percentage value from 0-100 of how close this measurement is to
    /// completion.
    /// </summary>
    public required int ProgressPercentage { get; init; }
}