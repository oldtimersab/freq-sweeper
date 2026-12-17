using System.Globalization;
using System.IO;
using System.Threading;
using RohdeSchwarz.RsInstrument;

internal static class Program
{
    private const string ResourceName = "TCPIP::192.168.1.2::5025::SOCKET";
    private const string InstrumentOptions = "SelectVisa=SocketIO";

    private static int Main(string[] args)
    {
        if (args.Length == 1 && args[0] is "-h" or "--help")
        {
            PrintUsage();
            return 0;
        }

        if (args.Length is < 3 or > 4)
        {
            PrintUsage();
            return 2;
        }

        if (!TryParseDouble(args[0], out var startFrequency) ||
            !TryParseDouble(args[1], out var endFrequency) ||
            !int.TryParse(args[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var points))
        {
            Console.Error.WriteLine("Frequencies must be numbers in Hz and points must be an integer.");
            return 2;
        }

        if (!double.IsFinite(startFrequency) || !double.IsFinite(endFrequency) ||
            startFrequency <= 0 || endFrequency <= startFrequency || points < 2)
        {
            Console.Error.WriteLine("Require 0 < startFrequency < endFrequency and at least 2 points.");
            return 2;
        }

        var spacingText = args.Length == 4 ? args[3] : AskForSpacing();
        if (!TryParseSpacing(spacingText, out var logarithmic))
        {
            Console.Error.WriteLine("Spacing must be 'linear' or 'log'.");
            return 2;
        }

        try
        {
            RunSweep(startFrequency, endFrequency, points, logarithmic);
            return 0;
        }
        catch (RsInstrumentException exception)
        {
            Console.Error.WriteLine($"Instrument error: {exception.Message}");
            return 1;
        }
        catch (IOException exception)
        {
            Console.Error.WriteLine($"Could not write sweep results: {exception.Message}");
            return 1;
        }
        catch (UnauthorizedAccessException exception)
        {
            Console.Error.WriteLine($"Could not access the results file: {exception.Message}");
            return 1;
        }
        catch (InvalidOperationException exception)
        {
            Console.Error.WriteLine(exception.Message);
            return 1;
        }
    }

    private static void RunSweep(double startFrequency, double endFrequency, int points, bool logarithmic)
    {
        Console.WriteLine("Connect B6 Aux Out to the device input, CH1 to Vin, and CH2 to Vout.");
        Console.WriteLine("The generator amplitude is left at its current setting.");
        Console.WriteLine($"Connecting to {ResourceName}...");

        using var instrument = new RsInstrument(ResourceName, InstrumentOptions);
        instrument.VisaTimeout = 5000;
        instrument.OpcTimeout = 30000;

        var originalGeneratorFunction = instrument.QueryString("WGEN:FUNC?");
        var originalGeneratorFrequency = instrument.QueryDouble("WGEN:FREQ?");
        var originalGeneratorOutput = instrument.QueryString("WGEN:OUTP?");
        var originalGeneratorAmplitude = instrument.QueryDouble("WGEN:VOLT?");
        var originalTimebaseScale = instrument.QueryDouble("TIM:SCAL?");
        var originalChannel1State = instrument.QueryString("CHAN1:STAT?");
        var originalChannel2State = instrument.QueryString("CHAN2:STAT?");
        var originalTriggerMode = instrument.QueryString("TRIG:A:MODE?");
        var originalTriggerType = instrument.QueryString("TRIG:A:TYPE?");
        var originalTriggerSlope = instrument.QueryString("TRIG:A:EDGE:SLOP?");
        var originalTriggerSource = instrument.QueryString("TRIG:A:SOUR?");
        var originalMeasurements = Enumerable.Range(1, 4)
            .Select(index => new MeasurementSetup(
                instrument.QueryString($"MEAS{index}:MAIN?"),
                instrument.QueryString($"MEAS{index}:SOUR?"),
                instrument.QueryString($"MEAS{index}:ENAB?")))
            .ToArray();

        var outputPath = Path.Combine(
            Environment.CurrentDirectory,
            $"frequency_sweep_{DateTime.Now:yyyyMMdd_HHmmss}.csv");

        try
        {
            instrument.WriteString("CHAN1:STAT ON");
            instrument.WriteString("CHAN2:STAT ON");
            instrument.WriteString("TRIG:A:MODE AUTO");
            instrument.WriteString("TRIG:A:TYPE EDGE");
            instrument.WriteString("TRIG:A:EDGE:SLOP POS");
            instrument.WriteString("TRIG:A:SOUR CH1");
            ConfigureMeasurement(instrument, 1, "PEAK", "CH1");
            ConfigureMeasurement(instrument, 2, "PEAK", "CH2");
            ConfigureMeasurement(instrument, 3, "PHASe", "CH1,CH2");
            ConfigureMeasurement(instrument, 4, "FREQuency", "CH1");
            instrument.WriteString("WGEN:FUNC SINusoid");
            instrument.WriteString("WGEN:OUTP ON");

            Console.WriteLine($"B6 output amplitude: {Format(originalGeneratorAmplitude)} V");
            Console.WriteLine($"Writing results to {outputPath}");
            Console.WriteLine("Set frequency (Hz), measured frequency (Hz), Vout/Vin, phase CH1-to-CH2 (deg)");

            using var csv = new StreamWriter(outputPath, false);
            csv.WriteLine("set_frequency_hz,measured_frequency_hz,vout_over_vin,phase_ch1_to_ch2_deg");

            for (var point = 0; point < points; point++)
            {
                var fraction = (double)point / (points - 1);
                var frequency = logarithmic
                    ? startFrequency * Math.Pow(endFrequency / startFrequency, fraction)
                    : startFrequency + (endFrequency - startFrequency) * fraction;

                instrument.WriteString($"WGEN:FREQ {Format(frequency)}");
                instrument.WriteString($"TIM:SCAL {Format(1.0 / frequency)}");
                Thread.Sleep(250);

                var captureTimeout = GetCaptureTimeoutMilliseconds(frequency);
                instrument.OpcTimeout = captureTimeout;
                instrument.WriteString("SING");
                instrument.QueryOpc();

                var inputPeakToPeak = instrument.QueryDouble("MEAS1:RES? PEAK");
                var outputPeakToPeak = instrument.QueryDouble("MEAS2:RES? PEAK");
                var phaseDegrees = instrument.QueryDouble("MEAS3:RES? PHASe");
                var measuredFrequency = instrument.QueryDouble("MEAS4:RES? FREQuency");

                if (!double.IsFinite(inputPeakToPeak) || inputPeakToPeak <= 0 ||
                    !double.IsFinite(outputPeakToPeak) || !double.IsFinite(phaseDegrees) ||
                    !double.IsFinite(measuredFrequency))
                {
                    throw new InvalidOperationException(
                        $"The scope returned an invalid measurement at {Format(frequency)} Hz. " +
                        "Check the signal level, trigger, and channel connections.");
                }

                var ratio = outputPeakToPeak / inputPeakToPeak;
                var row = $"{Format(frequency)},{Format(measuredFrequency)},{Format(ratio)},{Format(phaseDegrees)}";
                Console.WriteLine(row.Replace(',', ' '));
                csv.WriteLine(row);
                csv.Flush();
            }

            Console.WriteLine("Sweep completed.");
        }
        finally
        {
            instrument.WriteString("WGEN:OUTP OFF");
            instrument.WriteString($"WGEN:FUNC {originalGeneratorFunction}");
            instrument.WriteString($"WGEN:FREQ {Format(originalGeneratorFrequency)}");
            instrument.WriteString($"TIM:SCAL {Format(originalTimebaseScale)}");
            instrument.WriteString($"CHAN1:STAT {originalChannel1State}");
            instrument.WriteString($"CHAN2:STAT {originalChannel2State}");
            instrument.WriteString($"TRIG:A:MODE {originalTriggerMode}");
            instrument.WriteString($"TRIG:A:TYPE {originalTriggerType}");
            instrument.WriteString($"TRIG:A:EDGE:SLOP {originalTriggerSlope}");
            instrument.WriteString($"TRIG:A:SOUR {originalTriggerSource}");

            for (var index = 0; index < originalMeasurements.Length; index++)
            {
                var measurementNumber = index + 1;
                var setup = originalMeasurements[index];
                instrument.WriteString($"MEAS{measurementNumber}:MAIN {setup.Main}");
                instrument.WriteString($"MEAS{measurementNumber}:SOUR {setup.Source}");
                instrument.WriteString($"MEAS{measurementNumber}:ENAB {setup.Enabled}");
            }

            instrument.WriteString($"WGEN:OUTP {originalGeneratorOutput}");
        }
    }

    private static void ConfigureMeasurement(RsInstrument instrument, int index, string type, string source)
    {
        instrument.WriteString($"MEAS{index}:MAIN {type}");
        instrument.WriteString($"MEAS{index}:SOUR {source}");
        instrument.WriteString($"MEAS{index}:ENAB ON");
    }

    private static int GetCaptureTimeoutMilliseconds(double frequency)
    {
        var captureDurationSeconds = 10.0 / frequency;
        var timeoutMilliseconds = Math.Ceiling((captureDurationSeconds + 5.0) * 2000.0);
        if (!double.IsFinite(timeoutMilliseconds) || timeoutMilliseconds > int.MaxValue)
        {
            throw new InvalidOperationException(
                $"Frequency {Format(frequency)} Hz would require an unsupported acquisition timeout.");
        }

        return (int)Math.Max(30000, timeoutMilliseconds);
    }

    private static string AskForSpacing()
    {
        Console.Write("Sweep spacing (linear/log): ");
        return Console.ReadLine() ?? string.Empty;
    }

    private static bool TryParseDouble(string value, out double result) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out result);

    private static bool TryParseSpacing(string value, out bool logarithmic)
    {
        if (string.Equals(value, "linear", StringComparison.OrdinalIgnoreCase))
        {
            logarithmic = false;
            return true;
        }

        if (string.Equals(value, "log", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(value, "logarithmic", StringComparison.OrdinalIgnoreCase))
        {
            logarithmic = true;
            return true;
        }

        logarithmic = false;
        return false;
    }

    private static string Format(double value) => value.ToString("R", CultureInfo.InvariantCulture);

    private static void PrintUsage()
    {
        Console.WriteLine("Usage: FreqSweeper.ScpiSweepTest <startFrequencyHz> <endFrequencyHz> <points> [linear|log]");
        Console.WriteLine("If spacing is omitted, the program prompts for linear or logarithmic spacing.");
        Console.WriteLine("Example: FreqSweeper.ScpiSweepTest 100 100000 20 log");
    }

    private sealed record MeasurementSetup(string Main, string Source, string Enabled);

    /// <summary>
    /// *IDN? test, not part of frequency sweep.
    /// </summary>
    /// <returns></returns>
    private static int ConnectionTest()
    {
        string resourceName = "TCPIP::192.168.1.2::5025::SOCKET";
        string instrumentOptions = "SelectVisa=SocketIO";

        Console.WriteLine("Expected addresses: computer 192.168.1.1, oscilloscope 192.168.1.2.");
        Console.WriteLine($"Connecting to {resourceName}...");

        try
        {
            using var instrument = new RsInstrument(resourceName, instrumentOptions);
            instrument.VisaTimeout = 5000;

            var idn = instrument.QueryString("*IDN?");
            Console.WriteLine($"Instrument identification: {idn}");

            if (!idn.Contains("RTB", StringComparison.OrdinalIgnoreCase))
            {
                Console.Error.WriteLine("The connected instrument did not identify as an R&S RTB oscilloscope.");
                return 1;
            }

            Console.WriteLine("Connection test passed.");
            return 0;
        }
        catch (RsInstrumentException exception)
        {
            Console.Error.WriteLine($"Could not connect to the oscilloscope: {exception.Message}");
            return 1;
        }
                
    }
}
