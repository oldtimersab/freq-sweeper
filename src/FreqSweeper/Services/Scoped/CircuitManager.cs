using FreqSweeper.Models.Dtos;
using FreqSweeper.Services;

namespace FreqSweeper.Services.Scoped;

public sealed class CircuitManager(
    AccessController accessController,
    CircuitContext circuitContext)
{
    public async Task<TResult> UseAuthenticatedCircuitAsync<TResult>(
        Func<AuthenticatedCircuit, Task<TResult>> task)
    {
        return await task(new AuthenticatedCircuit
        {
            User = await accessController.LoadActiveUserAsync(),
            CircuitId = circuitContext.CircuitId
        });
    }
}