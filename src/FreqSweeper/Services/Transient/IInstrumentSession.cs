using FreqSweeper.Models.Exceptions;

namespace FreqSweeper.Services.Transient;

/// <summary>
/// Base functionality that every type of instrument should implement.
/// </summary>
public interface IInstrumentSession : IAsyncDisposable
{
    /// <summary>
    /// Queries the instrument for its identity information.
    /// </summary>
    /// <param name="ct">Cancels the query when the owning operation stops.</param>
    /// <returns>The identity information returned by the instrument.</returns>
    /// <exception cref="InstrumentCommunicationException">
    /// Communication with the instrument failed or timed out.
    /// </exception>
    Task<InstrumentInformation> LoadInstrumentInformationAsync(
        CancellationToken ct
    );
}
