namespace FreqSweeper.Services.Transient;

/// <summary>
/// Functionality that only oscilloscopes implement.
/// </summary>
public interface IOscilloscopeSession : IInstrumentSession
{
    /// <summary>
    /// Performs a frequency sweep and asynchronously yields each completed
    /// measurement point.
    /// </summary>
    /// <param name="parameters">The frequency range, point count, and spacing.</param>
    /// <param name="ct">
    /// Cancels the sweep. Implementations should restore instrument settings
    /// when enumeration ends, including when it is canceled.
    /// </param>
    /// <returns>A stream containing one result for each requested frequency.</returns>
    IAsyncEnumerable<FrequencySweepPointDto> RunFrequencySweepAsync(
        FrequencySweepParameters parameters,
        CancellationToken ct
    );
}
