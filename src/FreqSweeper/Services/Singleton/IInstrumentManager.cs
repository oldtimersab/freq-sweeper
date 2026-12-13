namespace FreqSweeper.Services.Singleton;

public interface IInstrumentManager
{
    Task<Subscription<InstrumentState>> SubscribeToInstrumentStateAsync(
        AuthenticatedCircuit connection);
}
