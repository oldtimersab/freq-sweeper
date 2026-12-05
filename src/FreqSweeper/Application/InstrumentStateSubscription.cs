using FreqSweeper.Models.Dtos;

namespace FreqSweeper.Application;

public sealed class InstrumentStateSubscription(
    InstrumentStateSnapshot initialSnapshot,
    IAsyncEnumerable<InstrumentStateUpdate> updates,
    Func<ValueTask> disposeAsync
) : IAsyncDisposable
{
    int _disposed;

    public InstrumentStateSnapshot InitialSnapshot { get; } = initialSnapshot;

    public IAsyncEnumerable<InstrumentStateUpdate> Updates { get; } = updates;

    public ValueTask DisposeAsync()
    {
        return Interlocked.Exchange(ref _disposed, 1) == 0
            ? disposeAsync()
            : ValueTask.CompletedTask;
    }
}
