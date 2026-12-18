namespace FreqSweeper.Models.Dtos;

/// <summary>
/// A subscription update that is sent for an ongoing frequency sweep every time
/// a frequency is measured.
/// </summary>
public sealed record FrequencySweepPointMeasured : SubscriptionUpdate
{
    /// <summary>
    /// The frequency sweep point that was measured for this update.
    /// </summary>
    public required FrequencySweepPointDto Point { get; init; }

    /// <summary>
    /// The new progress percentage until frequency sweep completion as of this
    /// update.
    /// </summary>
    public required int ProgressPercentage { get; init; }
}

/// <summary>
/// A subscription update that is sent when an ongoing measurement encounters an
/// error and has to stop.
/// </summary>
public sealed record MeasurementFailed : SubscriptionUpdate
{
    /// <summary>
    /// A message to display to the user, explaining why the measurement failed.
    /// </summary>
    public required string FailureMessage { get; init; }
}