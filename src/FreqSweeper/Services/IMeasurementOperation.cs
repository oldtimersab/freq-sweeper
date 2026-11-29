using FreqSweeper.Models.Entities;
using FreqSweeper.Models.Enums;

namespace FreqSweeper.Services;

/// <summary>
/// Executes one fully automated measurement. Implementations should report
/// progress and data through the context, honor cancellation, and return the
/// completed entity without persisting partial results.
/// </summary>
public interface IMeasurementOperation
{
    MeasurementKind Kind { get; }

    Task<Measurement> ExecuteAsync(
        MeasurementExecutionContext context,
        CancellationToken cancellationToken
    );
}
