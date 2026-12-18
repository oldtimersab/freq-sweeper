using FreqSweeper.Models.Enums;

namespace FreqSweeper.Models.Dtos;

/// <summary>
/// Describes a measurement list item used for the measurement list view.
/// </summary>
public record MeasurementListItem
{
    /// <summary>
    /// The database primary key corresponding to this item.
    /// </summary>
    public required Guid MeasurementId { get; init; }

    /// <summary>
    /// A name to represent this measurement. Initially generated from current
    /// date and time 
    /// </summary>
    public required string MeasurementName { get; init; }

    public required MeasurementKind Kind { get; init; }
    public required DateTime StartedAt { get; init; }
    public required TimeSpan Duration { get; init; }
    public required string InstrumentName { get; init; }
    public required string UserName { get; init; }
    public required MeasurementStatus Status { get; init; }

    /// <summary>
    /// A percentage value from 0-100 of how close this measurement is to
    /// completion. The value is 100 if the measurement has completed.
    /// </summary>
    public required int ProgressPercentage { get; init; }
}
