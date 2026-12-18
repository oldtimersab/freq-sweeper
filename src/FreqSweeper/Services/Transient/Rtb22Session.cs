using FreqSweeper.Models.Exceptions;
using System.Globalization;
using System.Runtime.CompilerServices;
using RohdeSchwarz.RsInstrument;

namespace FreqSweeper.Services.Transient;

/// <summary>
/// Runs identity queries and frequency sweeps against an already-opened R&amp;S
/// RTB22 instrument.
/// </summary>
public sealed class Rtb22Session : IOscilloscopeSession
{
    /// <summary>
    /// The open synchronous R&amp;S instrument connection owned by this session.
    /// </summary>
    readonly RsInstrument _instrument;

    /// <summary>
    /// Indicates whether the instrument connection has been disposed.
    /// </summary>
    int _disposed;

    /// <summary>
    /// Creates a session around an instrument connection configured by the
    /// instrument session factory.
    /// </summary>
    /// <param name="instrument">The open R&amp;S instrument connection.</param>
    public Rtb22Session(RsInstrument instrument)
    {
        ArgumentNullException.ThrowIfNull(instrument);
        _instrument = instrument;
    }

    /// <summary>
    /// Queries and parses the instrument's identification string on a worker
    /// thread.
    /// </summary>
    /// <param name="ct">Cancels work before or after synchronous driver calls.</param>
    /// <returns>The manufacturer, model, serial number, and firmware version.</returns>
    /// <exception cref="InstrumentCommunicationException">
    /// The query fails or returns an invalid identification string.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// Cancellation is requested before or after a synchronous driver call.
    /// </exception>
    public Task<InstrumentInformation> LoadInstrumentInformationAsync(
        CancellationToken ct
    )
    {
        ThrowIfDisposed();

        return Task.Run(
            () =>
            {
                ct.ThrowIfCancellationRequested();
                return ExecuteInstrumentOperation(() =>
                {
                    var identity = QueryString("*IDN?", ct);
                    var fields = identity.Split(
                        ',',
                        4,
                        StringSplitOptions.TrimEntries
                    );
                    if (fields.Length != 4 || fields.Any(string.IsNullOrWhiteSpace))
                    {
                        throw new InstrumentCommunicationException(
                            "The instrument returned an invalid *IDN? response."
                        );
                    }

                    return new InstrumentInformation(
                        fields[0],
                        fields[1],
                        fields[2],
                        fields[3]
                    );
                });
            },
            ct
        );
    }

    /// <summary>
    /// Configures the oscilloscope for a frequency sweep, yields each measured
    /// point, and restores the instrument's prior setup when enumeration ends.
    /// </summary>
    /// <param name="parameters">The frequency range, point count, and spacing.</param>
    /// <param name="ct">Cancels the sweep between synchronous driver calls.</param>
    /// <returns>A stream of measured frequency points.</returns>
    /// <exception cref="InstrumentCommunicationException">
    /// An R&amp;S driver operation fails.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The oscilloscope returns invalid measurements or the requested
    /// acquisition timeout is unsupported.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The sweep parameters are invalid or produce an invalid frequency.
    /// </exception>
    /// <exception cref="OperationCanceledException">
    /// Cancellation is requested during the sweep.
    /// </exception>
    public async IAsyncEnumerable<FrequencySweepPointDto> RunFrequencySweepAsync(
        FrequencySweepParameters parameters,
        [EnumeratorCancellation] CancellationToken ct
    )
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(parameters);
        ValidateParameters(parameters);

        var originalSetup = await Task.Run(
            () => ExecuteInstrumentOperation(() => CaptureInstrumentSetup(ct)),
            ct
        );

        try
        {
            await Task.Run(
                () => ExecuteInstrumentOperation(() => ConfigureSweep(ct)),
                ct
            );

            for (var pointIndex = 0; pointIndex < parameters.NumberOfPoints; pointIndex++)
            {
                ct.ThrowIfCancellationRequested();
                var frequency = CalculateFrequency(parameters, pointIndex);
                var point = await Task.Run(
                    () => ExecuteInstrumentOperation(
                        () => ReadFrequencyPoint(frequency, ct)
                    ),
                    ct
                );

                yield return point;
            }
        }
        finally
        {
            await Task.Run(
                () => ExecuteInstrumentOperation(
                    () => RestoreInstrumentSetup(originalSetup)
                )
            );
        }
    }

    /// <summary>
    /// Disposes the owned R&amp;S instrument connection on a worker thread.
    /// Repeated calls have no effect.
    /// </summary>
    /// <returns>A value task that completes when the connection is disposed.</returns>
    /// <exception cref="InstrumentCommunicationException">
    /// The R&amp;S driver reports an error while disposing the connection.
    /// </exception>
    public ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return ValueTask.CompletedTask;
        }

        return new ValueTask(
            Task.Run(() => ExecuteInstrumentOperation(_instrument.Dispose))
        );
    }

    /// <summary>
    /// Reads the instrument settings that the sweep will temporarily change.
    /// </summary>
    /// <param name="ct">Cancels between synchronous query operations.</param>
    /// <returns>A snapshot of the generator, display, trigger, and measurement settings.</returns>
    InstrumentSetup CaptureInstrumentSetup(CancellationToken ct)
    {
        var generatorFunction = QueryString("WGEN:FUNC?", ct);
        var generatorFrequency = QueryDouble("WGEN:FREQ?", ct);
        var generatorOutput = QueryString("WGEN:OUTP?", ct);
        var timebaseScale = QueryDouble("TIM:SCAL?", ct);
        var channel1State = QueryString("CHAN1:STAT?", ct);
        var channel2State = QueryString("CHAN2:STAT?", ct);
        var triggerMode = QueryString("TRIG:A:MODE?", ct);
        var triggerType = QueryString("TRIG:A:TYPE?", ct);
        var triggerSlope = QueryString("TRIG:A:EDGE:SLOP?", ct);
        var triggerSource = QueryString("TRIG:A:SOUR?", ct);
        var measurements = new MeasurementSetup[4];

        for (var index = 0; index < measurements.Length; index++)
        {
            ct.ThrowIfCancellationRequested();
            var measurementNumber = index + 1;
            measurements[index] = new MeasurementSetup
            {
                Main = QueryString($"MEAS{measurementNumber}:MAIN?", ct),
                Source = QueryString($"MEAS{measurementNumber}:SOUR?", ct),
                Enabled = QueryString($"MEAS{measurementNumber}:ENAB?", ct)
            };
        }

        return new InstrumentSetup
        {
            GeneratorFunction = generatorFunction,
            GeneratorFrequency = generatorFrequency,
            GeneratorOutput = generatorOutput,
            TimebaseScale = timebaseScale,
            Channel1State = channel1State,
            Channel2State = channel2State,
            TriggerMode = triggerMode,
            TriggerType = triggerType,
            TriggerSlope = triggerSlope,
            TriggerSource = triggerSource,
            OpcTimeout = _instrument.OpcTimeout,
            Measurements = measurements
        };
    }

    /// <summary>
    /// Configures channels, triggering, measurements, and waveform generation
    /// for the sweep.
    /// </summary>
    /// <param name="ct">Cancels between synchronous write operations.</param>
    void ConfigureSweep(CancellationToken ct)
    {
        WriteString("CHAN1:STAT ON", ct);
        WriteString("CHAN2:STAT ON", ct);
        WriteString("TRIG:A:MODE AUTO", ct);
        WriteString("TRIG:A:TYPE EDGE", ct);
        WriteString("TRIG:A:EDGE:SLOP POS", ct);
        WriteString("TRIG:A:SOUR CH1", ct);
        ConfigureMeasurement(1, "PEAK", "CH1", ct);
        ConfigureMeasurement(2, "PEAK", "CH2", ct);
        ConfigureMeasurement(3, "PHASe", "CH1,CH2", ct);
        ConfigureMeasurement(4, "FREQuency", "CH1", ct);
        WriteString("WGEN:FUNC SINusoid", ct);
        WriteString("WGEN:OUTP ON", ct);
    }

    /// <summary>
    /// Sets one sweep frequency, acquires a signal, and reads all measurements
    /// needed for its result point.
    /// </summary>
    /// <param name="frequency">The frequency to set, in hertz.</param>
    /// <param name="ct">Cancels between synchronous driver operations.</param>
    /// <returns>The set and measured frequencies, voltages, gain, and phase.</returns>
    /// <exception cref="InvalidOperationException">
    /// The instrument returns invalid data for this point.
    /// </exception>
    FrequencySweepPointDto ReadFrequencyPoint(
        double frequency,
        CancellationToken ct
    )
    {
        WriteString($"WGEN:FREQ {Format(frequency)}", ct);
        WriteString($"TIM:SCAL {Format(1.0 / frequency)}", ct);
        if (ct.WaitHandle.WaitOne(TimeSpan.FromMilliseconds(250)))
        {
            throw new OperationCanceledException(ct);
        }

        _instrument.OpcTimeout = GetCaptureTimeoutMilliseconds(frequency);
        WriteString("SING", ct);
        ct.ThrowIfCancellationRequested();
        _instrument.QueryOpc();
        ct.ThrowIfCancellationRequested();

        var inputVoltage = QueryDouble("MEAS1:RES? PEAK", ct);
        var outputVoltage = QueryDouble("MEAS2:RES? PEAK", ct);
        var phase = QueryDouble("MEAS3:RES? PHASe", ct);
        var measuredFrequency = QueryDouble("MEAS4:RES? FREQuency", ct);

        if (!double.IsFinite(inputVoltage)
            || inputVoltage <= 0
            || !double.IsFinite(outputVoltage)
            || outputVoltage < 0
            || !double.IsFinite(phase)
            || !double.IsFinite(measuredFrequency))
        {
            throw new InvalidOperationException(
                $"The oscilloscope returned invalid measurement data at {Format(frequency)} Hz."
            );
        }

        var gain = outputVoltage / inputVoltage;
        if (!double.IsFinite(gain))
        {
            throw new InvalidOperationException(
                $"The oscilloscope returned an invalid gain at {Format(frequency)} Hz."
            );
        }

        return new FrequencySweepPointDto
        {
            Frequency = frequency,
            MeasuredFrequency = measuredFrequency,
            InputVoltage = inputVoltage,
            OutputVoltage = outputVoltage,
            Gain = gain,
            Phase = phase
        };
    }

    /// <summary>
    /// Restores the settings captured before the sweep and restores the
    /// original operation-complete timeout.
    /// </summary>
    /// <param name="setup">The settings captured before sweep configuration.</param>
    void RestoreInstrumentSetup(InstrumentSetup setup)
    {
        WriteString("WGEN:OUTP OFF");
        WriteString($"WGEN:FUNC {setup.GeneratorFunction}");
        WriteString($"WGEN:FREQ {Format(setup.GeneratorFrequency)}");
        WriteString($"TIM:SCAL {Format(setup.TimebaseScale)}");
        WriteString($"CHAN1:STAT {setup.Channel1State}");
        WriteString($"CHAN2:STAT {setup.Channel2State}");
        WriteString($"TRIG:A:MODE {setup.TriggerMode}");
        WriteString($"TRIG:A:TYPE {setup.TriggerType}");
        WriteString($"TRIG:A:EDGE:SLOP {setup.TriggerSlope}");
        WriteString($"TRIG:A:SOUR {setup.TriggerSource}");

        for (var index = 0; index < setup.Measurements.Count; index++)
        {
            var measurementNumber = index + 1;
            var measurement = setup.Measurements[index];
            WriteString($"MEAS{measurementNumber}:MAIN {measurement.Main}");
            WriteString($"MEAS{measurementNumber}:SOUR {measurement.Source}");
            WriteString($"MEAS{measurementNumber}:ENAB {measurement.Enabled}");
        }

        WriteString($"WGEN:OUTP {setup.GeneratorOutput}");
        _instrument.OpcTimeout = setup.OpcTimeout;
    }

    /// <summary>
    /// Configures one oscilloscope measurement and enables it.
    /// </summary>
    /// <param name="index">The oscilloscope measurement slot.</param>
    /// <param name="type">The SCPI measurement type.</param>
    /// <param name="source">The channel or channels used by the measurement.</param>
    /// <param name="ct">Cancels between synchronous write operations.</param>
    void ConfigureMeasurement(
        int index,
        string type,
        string source,
        CancellationToken ct
    )
    {
        WriteString($"MEAS{index}:MAIN {type}", ct);
        WriteString($"MEAS{index}:SOUR {source}", ct);
        WriteString($"MEAS{index}:ENAB ON", ct);
    }

    /// <summary>
    /// Executes a synchronous string query while checking cancellation before
    /// and after the driver call.
    /// </summary>
    /// <param name="command">The SCPI query to send.</param>
    /// <param name="ct">The operation cancellation token.</param>
    /// <returns>The string returned by the instrument.</returns>
    string QueryString(string command, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var result = _instrument.QueryString(command);
        ct.ThrowIfCancellationRequested();
        return result;
    }

    /// <summary>
    /// Executes a synchronous numeric query while checking cancellation before
    /// and after the driver call.
    /// </summary>
    /// <param name="command">The SCPI query to send.</param>
    /// <param name="ct">The operation cancellation token.</param>
    /// <returns>The numeric value returned by the instrument.</returns>
    double QueryDouble(string command, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var result = _instrument.QueryDouble(command);
        ct.ThrowIfCancellationRequested();
        return result;
    }

    /// <summary>
    /// Executes a synchronous SCPI write while checking cancellation before
    /// and after the driver call.
    /// </summary>
    /// <param name="command">The SCPI command to send.</param>
    /// <param name="ct">The operation cancellation token.</param>
    void WriteString(string command, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        _instrument.WriteString(command);
        ct.ThrowIfCancellationRequested();
    }

    /// <summary>
    /// Executes a synchronous SCPI write without cancellation, for use while
    /// restoring the original instrument setup.
    /// </summary>
    /// <param name="command">The SCPI command to send.</param>
    void WriteString(string command)
    {
        _instrument.WriteString(command);
    }

    /// <summary>
    /// Calculates one requested sweep frequency using the configured spacing.
    /// </summary>
    /// <param name="parameters">The sweep range, count, and spacing.</param>
    /// <param name="pointIndex">The zero-based index of the point in the sweep.</param>
    /// <returns>The frequency to set, in hertz.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The calculated frequency is not finite and positive.
    /// </exception>
    static double CalculateFrequency(
        FrequencySweepParameters parameters,
        int pointIndex
    )
    {
        var fraction = (double)pointIndex / (parameters.NumberOfPoints - 1);
        var frequency = parameters.Logarithmic
            ? parameters.StartFrequency
                * Math.Pow(
                    parameters.StopFrequency / parameters.StartFrequency,
                    fraction
                )
            : parameters.StartFrequency
                + (parameters.StopFrequency - parameters.StartFrequency) * fraction;

        if (!double.IsFinite(frequency) || frequency <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(parameters),
                "The sweep parameters produce an invalid frequency."
            );
        }

        return frequency;
    }

    /// <summary>
    /// Calculates an operation-complete timeout long enough to acquire several
    /// cycles at the requested frequency, with a 30-second minimum.
    /// </summary>
    /// <param name="frequency">The requested frequency, in hertz.</param>
    /// <returns>The acquisition timeout, in milliseconds.</returns>
    /// <exception cref="InvalidOperationException">
    /// The requested frequency would require a timeout outside the supported
    /// integer range.
    /// </exception>
    static int GetCaptureTimeoutMilliseconds(double frequency)
    {
        var captureDurationSeconds = 10.0 / frequency;
        var timeoutMilliseconds = Math.Ceiling(
            (captureDurationSeconds + 5.0) * 2000.0
        );
        if (!double.IsFinite(timeoutMilliseconds)
            || timeoutMilliseconds > int.MaxValue)
        {
            throw new InvalidOperationException(
                $"Frequency {Format(frequency)} Hz would require an unsupported acquisition timeout."
            );
        }

        return (int)Math.Max(30000, timeoutMilliseconds);
    }

    /// <summary>
    /// Formats a number using round-trip precision and invariant culture for
    /// SCPI command arguments.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>The culture-independent numeric representation.</returns>
    static string Format(double value)
    {
        return value.ToString("R", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Validates the range and point count before changing instrument settings.
    /// </summary>
    /// <param name="parameters">The requested sweep configuration.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Frequencies are not finite and strictly increasing from a positive start,
    /// or fewer than two points are requested.
    /// </exception>
    static void ValidateParameters(FrequencySweepParameters parameters)
    {
        if (!double.IsFinite(parameters.StartFrequency)
            || !double.IsFinite(parameters.StopFrequency)
            || parameters.StartFrequency <= 0
            || parameters.StopFrequency <= parameters.StartFrequency)
        {
            throw new ArgumentOutOfRangeException(
                nameof(parameters),
                "Require finite frequencies where 0 < start frequency < stop frequency."
            );
        }

        if (parameters.NumberOfPoints < 2)
        {
            throw new ArgumentOutOfRangeException(
                nameof(parameters),
                "A frequency sweep requires at least two points."
            );
        }
    }

    /// <summary>
    /// Executes a synchronous operation and translates R&amp;S driver failures
    /// into the protocol-neutral communication exception.
    /// </summary>
    /// <typeparam name="T">The operation's result type.</typeparam>
    /// <param name="operation">The synchronous instrument operation.</param>
    /// <returns>The operation's result.</returns>
    /// <exception cref="InstrumentCommunicationException">
    /// The R&amp;S driver throws an instrument exception.
    /// </exception>
    static T ExecuteInstrumentOperation<T>(Func<T> operation)
    {
        try
        {
            return operation();
        }
        catch (RsInstrumentException exception)
        {
            throw new InstrumentCommunicationException(
                "Communication with the R&S instrument failed.",
                exception
            );
        }
    }

    /// <summary>
    /// Executes a synchronous action and translates R&amp;S driver failures into
    /// the protocol-neutral communication exception.
    /// </summary>
    /// <param name="operation">The synchronous instrument action.</param>
    /// <exception cref="InstrumentCommunicationException">
    /// The R&amp;S driver throws an instrument exception.
    /// </exception>
    static void ExecuteInstrumentOperation(Action operation)
    {
        try
        {
            operation();
        }
        catch (RsInstrumentException exception)
        {
            throw new InstrumentCommunicationException(
                "Communication with the R&S instrument failed.",
                exception
            );
        }
    }

    /// <summary>
    /// Throws if this session's instrument connection has already been disposed.
    /// </summary>
    /// <exception cref="ObjectDisposedException">
    /// The session has already been disposed.
    /// </exception>
    void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(
            Volatile.Read(ref _disposed) != 0,
            this
        );
    }

    /// <summary>
    /// Stores all instrument settings modified during a sweep so they can be
    /// restored when the sweep ends.
    /// </summary>
    sealed record InstrumentSetup
    {
        /// <summary>The generator's original waveform function.</summary>
        public required string GeneratorFunction { get; init; }

        /// <summary>The generator's original frequency, in hertz.</summary>
        public required double GeneratorFrequency { get; init; }

        /// <summary>The generator's original output state.</summary>
        public required string GeneratorOutput { get; init; }

        /// <summary>The original oscilloscope timebase scale.</summary>
        public required double TimebaseScale { get; init; }

        /// <summary>The original state of channel one.</summary>
        public required string Channel1State { get; init; }

        /// <summary>The original state of channel two.</summary>
        public required string Channel2State { get; init; }

        /// <summary>The original trigger mode.</summary>
        public required string TriggerMode { get; init; }

        /// <summary>The original trigger type.</summary>
        public required string TriggerType { get; init; }

        /// <summary>The original trigger edge slope.</summary>
        public required string TriggerSlope { get; init; }

        /// <summary>The original trigger source.</summary>
        public required string TriggerSource { get; init; }

        /// <summary>The original operation-complete timeout, in milliseconds.</summary>
        public required int OpcTimeout { get; init; }

        /// <summary>The original configuration for each measurement slot.</summary>
        public required IReadOnlyList<MeasurementSetup> Measurements { get; init; }
    }

    /// <summary>
    /// Stores the original type, source, and enabled state of one oscilloscope
    /// measurement slot.
    /// </summary>
    sealed record MeasurementSetup
    {
        /// <summary>The original measurement type.</summary>
        public required string Main { get; init; }

        /// <summary>The original measurement source.</summary>
        public required string Source { get; init; }

        /// <summary>The original measurement enabled state.</summary>
        public required string Enabled { get; init; }
    }
}
