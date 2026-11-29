using FreqSweeper.Models.Enums;

namespace FreqSweeper.Models.Entities;

/// <summary>
/// Represents a database row in a generic table called Measurements, with data
/// common for all types of measurements.
/// </summary>
public abstract class Measurement : Entity
{
    /// <summary>
    /// Name given to this measurement by the user.
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// Foreign key for many-to-one relationship from this measurement to the
    /// user that performed it.
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Many-to-one relationship from this measurement to the user that
    /// performed it.
    /// </summary>
    public User User { get; set; } = null!;

    /// <summary>
    /// Foreign key for many-to-one relationship from this measurement to the
    /// instrument it was performed on.
    /// </summary>
    public Guid InstrumentId { get; set; }

    /// <summary>
    /// Many-to-one relationship from this measurement to the instrument it was
    /// performed on.
    /// </summary>
    public Instrument Instrument { get; set; } = null!;

    /// <summary>
    /// The date and time when this measurement was started to be performed.
    /// </summary>
    public DateTime StartedAt { get; set; }

    /// <summary>
    /// The date and time when this measurement completed.
    /// </summary>
    public DateTime CompletedAt { get; set; }
}
