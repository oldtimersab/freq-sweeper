using FreqSweeper.Application;
using FreqSweeper.Models.Dtos;

namespace FreqSweeper.Services;

public interface IInstrumentManager
{
    Task<InstrumentStateSubscription> SubscribeToInstrumentStateAsync(
        AuthenticatedCircuit connection);
}
