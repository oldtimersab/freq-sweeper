using FreqSweeper.Models.Enums;

namespace FreqSweeper.Models.Dtos;

public sealed record MeasurementListItemDto
{
    public required Guid Id { get; init; }
    public required string MeasurementName { get; init; }
    public required MeasurementKind Kind { get; init; }
    public required DateTime StartedAt { get; init; }
    public required TimeSpan Duration { get; init; }
    public required string InstrumentName { get; init; }
    public required string? UserName { get; init; }
    public required MeasurementStatus Status { get; init; }
    public required int ProgressPercentage { get; init; } // 0–100
}
