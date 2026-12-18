namespace FreqSweeper.Models.Dtos;

/// <summary>
/// Represents the results measured for a specific frequency during a frequency
/// sweep.
/// </summary>
public sealed record FrequencySweepPointDto
{
    /// <summary>
    /// The frequency value in Hz that was set for this data point.
    /// </summary>
    public required double Frequency { get; init; }

    /// <summary>
    /// The frequency measured by the oscilloscope in Hz, or null when this
    /// measurement was loaded from historical data that did not store it.
    /// </summary>
    public required double? MeasuredFrequency { get; init; }

    /// <summary>
    /// The measured peak-to-peak input voltage in V using the first probe of
    /// the oscilloscope.
    /// </summary>
    public required double InputVoltage { get; init; }

    /// <summary>
    /// The measured peak-to-peak output voltage in V using the second probe of
    /// the oscilloscope.
    /// </summary>
    public required double OutputVoltage { get; init; }

    /// <summary>
    /// The linear ratio of the measured output voltage to the measured input
    /// voltage.
    /// </summary>
    public required double Gain { get; init; }

    /// <summary>
    /// The phase difference between the input and output signals, measured
    /// from the time offset between corresponding signal points, in degrees.
    /// </summary>
    public required double Phase { get; init; }
}