using FreqSweeper.Models.Dtos;
using FreqSweeper.Services;

namespace FreqSweeper.Application;

public sealed class InstrumentService(
    AccessController accessController,
    IInstrumentManager instrumentManager,
    CircuitContext circuitContext
    )
{
    public async Task<InstrumentStateSubscription>
    SubscribeToInstrumentStateAsync()
    {
        return await instrumentManager.SubscribeToInstrumentStateAsync(
            new AuthenticatedCircuit
            {
                User = await accessController.LoadActiveUserAsync(),
                CircuitId = circuitContext.CircuitId
            }
        );
    }
}