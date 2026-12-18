namespace FreqSweeper.Models.Dtos;

public sealed record OngoingFrequencySweep
{
    /// <summary>
    /// The parameters provided by the user who started this frequency sweep.
    /// </summary>
    public required FrequencySweepParameters Parameters { get; init; }

    /// <summary>
    /// A subscription to the data being returned for this ongoing frequency
    /// sweep.
    /// </summary>
    public required Subscription<FrequencySweepPointMeasured> Subscription { get; init; }
}
