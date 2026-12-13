namespace FreqSweeper.Services.Scoped;

public sealed class CircuitManager
{
    readonly AccessController _accessController;

    readonly CircuitContext _circuitContext;

    public CircuitManager(
        AccessController accessController,
        CircuitContext circuitContext)
    {
        _accessController = accessController;
        _circuitContext = circuitContext;
    }

    public async Task<TResult> UseAuthenticatedCircuitAsync<TResult>(
        Func<AuthenticatedCircuit, Task<TResult>> task)
    {
        return await task(new AuthenticatedCircuit
        {
            User = await _accessController.LoadActiveUserAsync(),
            CircuitId = _circuitContext.CircuitId
        });
    }
}