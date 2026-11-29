namespace FreqSweeper.Models.Entities;

/// <summary>
/// Represents a database row in a table called FrequencySweepPoints, with data
/// containing the result of one frequency measurement of a FrequencySweep.
/// </summary>
public sealed class FrequencySweepPoint : Entity
{
    /// <summary>
    /// Foreign key for many-to-one relationship from this frequency sweep point to the
    /// frequency sweep it is part of.
    /// </summary>
    public Guid FrequencySweepId { get; set; }

    /// <summary>
    /// Many-to-one relationship from this frequency sweep point to the
    /// frequency sweep it is part of.
    /// </summary>
    public FrequencySweep FrequencySweep { get; set; } = null!;

    /// <summary>
    /// The frequency that this frequency sweep measurement point was performed
    /// for.
    /// </summary>
    public double Frequency { get; set; }

    /// <summary>
    /// The measured output voltage.
    /// </summary>
    public double OutputVoltage { get; set; }

    /// <summary>
    /// The measured output phase.
    /// </summary>
    public double Phase { get; set; }

    // TODO: Figure out how the time-domain graphs for each frequency
    // measurement should be stored.
}