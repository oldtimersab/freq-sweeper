using FreqSweeper.Models.Dtos;
using FreqSweeper.Models.Enums;

namespace FreqSweeper.Services;

public abstract record MeasurementRunUpdate;

public sealed record MeasurementProgressUpdate(int ProgressPercentage)
    : MeasurementRunUpdate;

public sealed record MeasurementStatusUpdate(MeasurementStatus Status)
    : MeasurementRunUpdate;

public sealed record MeasurementDataUpdate<TData>(TData Data)
    : MeasurementRunUpdate;

public abstract record MeasurementListUpdate;

public sealed record MeasurementListItemUpserted(MeasurementListItemDto Item)
    : MeasurementListUpdate;

public sealed record MeasurementListItemRemoved(Guid MeasurementId)
    : MeasurementListUpdate;
