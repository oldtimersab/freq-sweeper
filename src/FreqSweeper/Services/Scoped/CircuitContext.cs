using Microsoft.AspNetCore.Components.Server.Circuits;

namespace FreqSweeper.Services.Scoped;

/// <summary>
/// Exposes the Blazor circuit ID of the current scoped service context.
/// </summary>
public sealed class CircuitContext : CircuitHandler
{
    /// <summary>
    /// The Blazor circuit ID of the current scoped service context. Throws if
    /// the circuit has not opened yet.
    /// </summary>
    public string CircuitId
    {
        get => field ??
        throw new InvalidOperationException(
            "Tried to fetch Blazor circuit ID before the circuit had opened.");
        private set;
    }

    public override Task OnCircuitOpenedAsync(
        Circuit circuit,
        CancellationToken cancellationToken
    )
    {
        CircuitId = circuit.Id;
        return Task.CompletedTask;
    }
}
