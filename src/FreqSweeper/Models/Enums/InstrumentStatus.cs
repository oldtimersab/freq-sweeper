namespace FreqSweeper.Models.Enums;

/// <summary>
/// Display status of an instrument in the Instrument view.
/// </summary>
public enum InstrumentStatus
{
    /// <summary>
    /// Reachable and no active session ("Tillgänglig · ingen aktiv session").
    /// </summary>
    Online,

    /// <summary>
    /// An automated session (e.g. frequency sweep) is running on this
    /// instrument; the card shows the progress string and bar.
    /// </summary>
    Busy,

    /// <summary>
    /// Not reachable; the card shows when it was last online.
    /// </summary>
    Offline
}
