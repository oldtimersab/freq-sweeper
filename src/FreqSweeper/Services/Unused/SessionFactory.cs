namespace FreqSweeper.Services;

public class SessionFactory
{
    public async Task<IOscilloscopeSession> OpenOscilloscopeSessionAsync(
        Instrument instrument, CancellationToken ct
    )
    {
        if (instrument.InstrumentType == InstrumentType.RTB2)
        {
            
            
        }
        throw new Exception();
    }
}
