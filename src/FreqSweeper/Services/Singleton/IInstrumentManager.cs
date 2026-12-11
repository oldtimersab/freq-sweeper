using FreqSweeper.Models.Dtos;

namespace FreqSweeper.Services.Singleton;

public interface IInstrumentManager
{
    Task<InstrumentStateSubscription> SubscribeToInstrumentStateAsync(
        AuthenticatedCircuit connection);
}
