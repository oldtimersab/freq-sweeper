namespace FreqSweeper.Models.Dtos;

public sealed record FrequencySweepPointDto
{
    public required double Frequency { get; init; }
    public required double OutputVoltage { get; init; }
    public required double Phase { get; init; }
}