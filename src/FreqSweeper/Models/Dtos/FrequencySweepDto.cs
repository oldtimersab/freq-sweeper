namespace FreqSweeper.Models.Dtos;

public sealed record FrequencySweepDto : MeasurementListItem
{
    public required FrequencySweepParameters Parameters { get; init; }

    /// <summary>
    /// Ripple value calculated from the data of a completed frequency sweep.
    /// Null if this is an ongoing frequency sweep.
    /// </summary>
    public required double? Ripple { get; init; }

    /// <summary>
    /// Cut-off frequency calculated from the data of a completed frequency
    /// sweep. Null if this is an ongoing frequency sweep.
    /// </summary>
    public required double? CutoffFrequency { get; init; }

    /// <summary>
    /// The points measured for each frequency of this frequency sweep.
    /// Incomplete if this is an ongoing frequency sweep.
    /// </summary>
    public required IReadOnlyList<FrequencySweepPointDto> Points { get; init; }
}