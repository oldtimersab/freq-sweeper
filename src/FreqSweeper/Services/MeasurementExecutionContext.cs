using FreqSweeper.Models.Entities;

namespace FreqSweeper.Services;

public sealed class MeasurementExecutionContext
{
    readonly Action<int> _reportProgress;
    readonly Action<MeasurementRunUpdate> _publishUpdate;

    internal MeasurementExecutionContext(
        Guid measurementId,
        Guid userId,
        string? userName,
        string measurementName,
        DateTime startedAtUtc,
        Instrument instrument,
        Action<int> reportProgress,
        Action<MeasurementRunUpdate> publishUpdate
    )
    {
        MeasurementId = measurementId;
        UserId = userId;
        UserName = userName;
        MeasurementName = measurementName;
        StartedAtUtc = startedAtUtc;
        Instrument = instrument;
        _reportProgress = reportProgress;
        _publishUpdate = publishUpdate;
    }

    public Guid MeasurementId { get; }

    public Guid UserId { get; }

    public string? UserName { get; }

    public string MeasurementName { get; }

    public DateTime StartedAtUtc { get; }

    public Instrument Instrument { get; }

    public void ReportProgress(int percentage)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(percentage);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(percentage, 100);
        _reportProgress(percentage);
    }

    public void PublishData<TData>(TData data)
    {
        _publishUpdate(new MeasurementDataUpdate<TData>(data));
    }
}
