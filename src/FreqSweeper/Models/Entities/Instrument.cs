using FreqSweeper.Models.Enums;

namespace FreqSweeper.Models.Entities;

/// <summary>
/// Represents a database row containing information about an instrument.
/// </summary>
public class Instrument : Entity
{
    /// <summary>
    /// Friendly name entered by the admin user at instrument creation or
    /// renamed later on. Only one instrument can have the same name.
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// The instrument type of this instrument selected by the admin user at
    /// instrument creation from a list of supported types, such as RTB22.
    /// Used during session establishment to determine how to communicate with
    /// the instrument.
    /// </summary>
    public required InstrumentType InstrumentType { get; set; }

    /// <summary>
    /// If true, instructs the system to use the specified network parameters of
    /// this entity to connect via TCP. Otherwise use parameters for USB to
    /// connect via USB.
    /// </summary>
    public bool UseTcp { get; set; }

    /// <summary>
    /// Hostname or IP address to access the instrument from the perspective of
    /// the application server.
    /// </summary>
    public string? Hostname { get; set; }

    /// <summary>
    /// Port number to access the instrument from the perspective of application
    /// server.
    /// </summary>
    public int? Port { get; set; }

    /// <summary>
    /// Optional group that this instrument can belong to. Instruments of the
    /// same group can be grouped in the instruments view. For example "Lab
    /// bench 1".
    /// </summary>
    public string? Group { get; set; }

    /// <summary>
    /// Manufacturer information fetched when a session to the instrument is
    /// established. Stored value and newly fetched value can be compared to see
    /// if the instrument has been tampered with since the previous session.
    /// </summary>
    public string? Manufacturer { get; set; }

    /// <summary>
    /// Model information fetched when a session to the instrument is
    /// established. Stored value and newly fetched value can be compared to see
    /// if the instrument has been tampered with since the previous session.
    /// </summary>
    public string? Model { get; set; }

    /// <summary>
    /// Serial number information fetched when a session to the instrument is
    /// established. Stored value and newly fetched value can be compared to see
    /// if the instrument has been tampered with since the previous session.
    /// </summary>
    public string? SerialNumber { get; set; }

    /// <summary>
    /// Firmware version information fetched when a session to the instrument is
    /// established. Stored value and newly fetched value can be compared to see
    /// if the instrument has been tampered with since the previous session.
    /// </summary>
    public string? FirmwareVersion { get; set; }

    /// <summary>
    /// One-to-many relationship from this instrument to every measurement it
    /// has performed.
    /// </summary>
    public List<Measurement> Measurements { get; } = [];
}
