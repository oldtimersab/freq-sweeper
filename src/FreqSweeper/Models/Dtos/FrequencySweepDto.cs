namespace FreqSweeper.Models.Dtos;

public sealed record FrequencySweepDto
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public required DateTime StartedAt { get; init; }
    public required DateTime CompletedAt { get; init; }
    public required string InstrumentName { get; init; }
    public required string? UserName { get; init; }
    public required double StartFrequency { get; init; }
    public required double StopFrequency { get; init; }
    public required int NumberOfPoints { get; init; }
    public required double Ripple { get; init; }
    public required double CutoffFrequency { get; init; }
    public required IReadOnlyList<FrequencySweepPointDto> Points { get; init; }
}