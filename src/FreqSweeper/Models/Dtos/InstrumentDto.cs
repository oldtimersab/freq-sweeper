using FreqSweeper.Models.Enums;

namespace FreqSweeper.Models.Dtos;

public sealed record InstrumentDto
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public required InstrumentType InstrumentType { get; init; }
    public required bool UseTcp { get; init; }
    public required string? Hostname { get; init; }
    public required int? Port { get; init; }
}
