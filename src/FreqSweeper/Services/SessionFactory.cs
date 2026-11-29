using System;
using FreqSweeper.Models.Entities;
using FreqSweeper.Models.Enums;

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
