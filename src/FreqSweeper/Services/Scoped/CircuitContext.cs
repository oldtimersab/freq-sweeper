using Microsoft.AspNetCore.Components.Server.Circuits;

namespace FreqSweeper.Services.Scoped;

/// <summary>
/// Exposes the Blazor circuit ID of the current scoped service context.
/// </summary>
public sealed class CircuitContext : CircuitHandler
{
    string? circuitId;

    /// <summary>
    /// The Blazor circuit ID of the current scoped service context. Throws if
    /// the circuit has not opened yet.
    /// </summary>
    public string CircuitId => circuitId ??
        throw new InvalidOperationException(
            "Tried to fetch Blazor circuit ID before the circuit had opened.");

    public override Task OnCircuitOpenedAsync(
        Circuit circuit,
        CancellationToken cancellationToken
    )
    {
        circuitId = circuit.Id;
        return Task.CompletedTask;
    }
}
