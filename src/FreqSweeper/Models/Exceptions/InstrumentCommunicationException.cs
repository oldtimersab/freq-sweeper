namespace FreqSweeper.Models.Exceptions;

/// <summary>
/// Indicates that an instrument session could not communicate with its
/// instrument.
/// </summary>
public sealed class InstrumentCommunicationException : Exception
{
    /// <summary>
    /// Creates an exception describing an instrument communication failure.
    /// </summary>
    /// <param name="message">A description of the failure.</param>
    public InstrumentCommunicationException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Creates an exception describing an instrument communication failure
    /// caused by another exception.
    /// </summary>
    /// <param name="message">A description of the failure.</param>
    /// <param name="innerException">The exception that caused the failure.</param>
    public InstrumentCommunicationException(
        string message,
        Exception innerException
    )
        : base(message, innerException)
    {
    }
}
