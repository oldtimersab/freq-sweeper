namespace FreqSweeper.Models.Dtos;

/// <summary>
/// Parameters provided by user for a frequency sweep they want to perform on a
/// given oscilloscope.
/// </summary>
public sealed record FrequencySweepParameters
{
    /// <summary>
    /// Frequency in Hz to start the frequency sweep from. Must be lower than
    /// StopFrequency.
    /// </summary>
    public required double StartFrequency { get; init; }

    /// <summary>
    /// Frequency in Hz to end the frequency sweep at. Must be greater than
    /// StartFrequency.
    /// </summary>
    public required double StopFrequency { get; init; }

    /// <summary>
    /// The number of frequencies to perform the frequency sweep for, including
    /// start- and stop frequency. Cannot be less than 2.
    /// Frequency step length is given by
    /// (StopFrequency - StartFrequency) / (NumberOfPoints - 1)
    /// and tells the next frequency to test, starting from StartFrequency.
    /// </summary>
    public required int NumberOfPoints { get; init; }

    /// <summary>
    /// Whether frequencies are distributed logarithmically instead of linearly.
    /// </summary>
    public required bool Logarithmic { get; init; }
}
