namespace FreqSweeper.Models.Dtos;

/// <summary>
/// Represents an authenticated real-time Blazor circuit connection for some
/// user.
/// </summary>
public sealed record AuthenticatedCircuit
{
    /// <summary>
    /// The authenticated user.
    /// </summary>
    public required UserDto User { get; init; }

    /// <summary>
    /// The ID of the Blazor circuit. The same user can have multiple circuits,
    /// for example by connecting across multiple devices or browser tabs.
    /// </summary>
    public required string CircuitId { get; init; }
}
