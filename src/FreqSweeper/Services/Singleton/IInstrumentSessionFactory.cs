using FreqSweeper.Models.Exceptions;

namespace FreqSweeper.Services.Singleton;

/// <summary>
/// Creates protocol-specific sessions for configured instruments.
/// </summary>
public interface IInstrumentSessionFactory
{
    /// <summary>
    /// Opens a session for an instrument. Communication failures are reported
    /// as <see cref="InstrumentCommunicationException"/>.
    /// </summary>
    /// <param name="instrument">The instrument configuration to use.</param>
    /// <returns>An opened session that must be disposed after use.</returns>
    /// <exception cref="InstrumentCommunicationException">
    /// The instrument could not be reached or the session could not be opened.
    /// </exception>
    IInstrumentSession CreateInstrumentSession(InstrumentDto instrument);
}
