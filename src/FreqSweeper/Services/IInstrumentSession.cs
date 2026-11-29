using System;
using FreqSweeper.Models;

namespace FreqSweeper.Services;

/// <summary>
/// Base functionality that every type of instrument should implement.
/// </summary>
public interface IInstrumentSession : IAsyncDisposable
{
    Task<InstrumentInformation> LoadInstrumentInformationAsync(
        CancellationToken ct
    );
}
