namespace FreqSweeper.Models.Entities;

/// <summary>
/// Represents a database row in a table called FrequencySweeps, with data
/// specific to FrequencySweep extending the generic Measurements table.
/// </summary>
public sealed class FrequencySweep : Measurement
{
    /// <summary>
    /// The lowest frequency that this frequency sweep covered.
    /// </summary>
    public double StartFrequency { get; set; }

    /// <summary>
    /// The highest frequency that this frequency sweep covered.
    /// </summary>
    public double StopFrequency { get; set; }

    /// <summary>
    /// Determines the amount of frequencies in between and including start- and
    /// stop frequency, that this frequency sweep was performed over.
    /// </summary>
    public int NumberOfPoints { get; set; }

    /// <summary>
    /// Ripple calculated from all the points of this frequency sweep.
    /// </summary>
    public double Ripple { get; set; }

    /// <summary>
    /// Cutoff frequency calculated from all the points of this frequency sweep.
    /// </summary>
    public double CutoffFrequency { get; set; }

    /// <summary>
    /// One-to-many relationship from this frequency sweeep to every measurement
    /// point made for it.
    /// </summary>
    public List<FrequencySweepPoint> Points { get; } = [];
}