namespace FreqSweeper.Models.Enums;

/// <summary>
/// Defines the real-time status of an instrument.
/// </summary>
public enum InstrumentStatus
{
    /// <summary>
    /// The server is unable to communicate with the instrument using the
    /// provided credentials of the instrument.
    /// </summary>
    Offline,

    /// <summary>
    /// The server is able to communicate with the instrument using the
    /// provided credentials of the instrument.
    /// </summary>
    Online,

    /// <summary>
    /// The instrument is currently in use by some user performing a
    /// measurement.
    /// </summary>
    InUse,

    /// <summary>
    /// The instrument has recently failed a measurement.
    /// </summary>
    Failed
}