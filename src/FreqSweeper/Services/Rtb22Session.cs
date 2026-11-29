using FreqSweeper.Models;
using RohdeSchwarz.RsInstrument;

namespace FreqSweeper.Services;

/// <summary>
/// Represents an established session towards a Rhode & Schwarz RTB22
/// oscilloscope. Since <see cref="RsInstrument"/> does not implement
/// async/await, this class wraps the commands it sends to the instrument in
/// <see cref="Task.Run"/> calls so as not to block on each I/O operation.
/// </summary>
/// <param name="instrument"></param>
public class Rtb22Session(RsInstrument instrument) : IOscilloscopeSession
{
    public async ValueTask DisposeAsync()
    {
        // Dispose of unmanaged resources.
        await Task.Run(instrument.Dispose);

        // Suppress finalization.
        GC.SuppressFinalize(this);
    }

    public Task<InstrumentInformation>
    LoadInstrumentInformationAsync(CancellationToken ct)
    {
        throw new NotImplementedException();
    }

    public IAsyncEnumerable<FrequencySweepPoint>
    RunFrequencySweepAsync(FrequencySweepParameters parameters,
    CancellationToken ct)
    {
        throw new NotImplementedException();
    }
}