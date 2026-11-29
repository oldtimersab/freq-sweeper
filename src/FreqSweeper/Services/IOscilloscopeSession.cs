using System;
using FreqSweeper.Models;

namespace FreqSweeper.Services;

/// <summary>
/// Functionality that only oscilloscopes implement.
/// </summary>
public interface IOscilloscopeSession : IInstrumentSession
{
    /// <summary>
    /// Performs a frequency sweep on the oscilloscope of this session using
    /// provided parameters.
    /// </summary>
    /// <param name="parameters"></param>
    /// <param name="ct"></param>
    /// <returns></returns>
    IAsyncEnumerable<FrequencySweepPoint> RunFrequencySweepAsync(
        FrequencySweepParameters parameters,
        CancellationToken ct
    );
}
