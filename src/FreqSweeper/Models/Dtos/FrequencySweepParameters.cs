namespace FreqSweeper.Models.Dtos;

/// <summary>
/// Parameters provided by user for a frequency sweep they want to perform on a
/// given oscilloscope.
/// </summary>
public record FrequencySweepParameters(
    double StartFrequency,
    double StopFrequency,
    int NumberOfPoints
);
