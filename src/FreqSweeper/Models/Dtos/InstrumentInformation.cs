namespace FreqSweeper.Models.Dtos;

/// <summary>
/// Information unique to a specific instrument. It is fetched from an
/// instrument every time a session is established to it and verified against
/// stored data to ensure that the instrument has not been tampered with.
/// </summary>
/// <param name="Manufacturer"></param>
/// <param name="Model"></param>
/// <param name="SerialNumber"></param>
/// <param name="FirmwareVersion"></param>
public record InstrumentInformation(
    string Manufacturer,
    string Model,
    string SerialNumber,
    string FirmwareVersion
);
