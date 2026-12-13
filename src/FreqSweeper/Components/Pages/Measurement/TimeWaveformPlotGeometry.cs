namespace FreqSweeper.Components.Pages.Measurement;

/// <summary>
/// Pure coordinate math for the time-domain waveform plot (T5). No Blazor or
/// other framework dependencies so it can be unit-tested in isolation.
///
/// The waveform is synthesized on demand from the selected sweep point:
/// v(t) = A·sin(2πft + φ) with A = OutputVoltage and φ = Phase of that point.
/// Raw oscilloscope samples are deliberately NOT stored — see the TODO in
/// Models/Entities/FrequencySweepPoint.cs; deciding how to persist real
/// time-domain samples is a separate schema decision for the group, not part
/// of T5.
///
/// Generic helpers (LinearTicks, MapY, PadRange, FormatNumber) are reused
/// from BodePlotGeometry so both plots share one implementation.
/// </summary>
public static class TimeWaveformPlotGeometry
{
    // ---- SVG canvas layout (viewBox units) --------------------------------

    public const double CanvasWidth = 900;
    public const double CanvasHeight = 320;
    public const double MarginLeft = 64;   // room for volt tick labels
    public const double MarginRight = 24;
    public const double MarginTop = 28;    // room for the panel unit label
    public const double MarginBottom = 56; // room for time tick labels + axis title

    public static double PlotLeft => MarginLeft;
    public static double PlotRight => CanvasWidth - MarginRight;
    public static double PlotWidth => PlotRight - PlotLeft;
    public static double PanelTop => MarginTop;
    public static double PanelBottom => CanvasHeight - MarginBottom;
    public static double PanelHeight => PanelBottom - PanelTop;

    // ---- Waveform -----------------------------------------------------------

    /// <summary>Number of periods shown on the x-axis (T5 asks for ~3–5).</summary>
    public const int PeriodsShown = 4;

    /// <summary>
    /// Number of samples used to draw one trace. A sine only needs a handful
    /// per period, so this is smooth at any frequency.
    /// </summary>
    public const int SampleCount = 401;

    /// <summary>Period T = 1/f in seconds. Guards against non-positive frequencies.</summary>
    public static double Period(double frequencyHz) => 1.0 / Math.Max(frequencyHz, 1e-9);

    /// <summary>
    /// v(t) = A·sin(2πft + φ), with the phase given in degrees (converted to
    /// radians here). A negative phase — as in a low-pass roll-off — shifts
    /// the wave to the right.
    /// </summary>
    public static double SampleValue(double tSeconds, double frequencyHz, double amplitudeV, double phaseDegrees)
        => amplitudeV * Math.Sin(2 * Math.PI * frequencyHz * tSeconds + DegreesToRadians(phaseDegrees));

    /// <summary>
    /// The full trace: SampleCount evenly spaced samples from t = 0 to
    /// PeriodsShown·T. Empty for non-positive frequencies.
    /// </summary>
    public static List<(double Time, double Voltage)> WaveformTrace(double frequencyHz, double amplitudeV, double phaseDegrees)
    {
        var trace = new List<(double Time, double Voltage)>(SampleCount);
        if (frequencyHz <= 0)
        {
            return trace;
        }

        double tMax = PeriodsShown * Period(frequencyHz);
        for (int i = 0; i < SampleCount; i++)
        {
            double t = tMax * i / (SampleCount - 1);
            trace.Add((t, SampleValue(t, frequencyHz, amplitudeV, phaseDegrees)));
        }

        return trace;
    }

    /// <summary>
    /// Voltage axis range: ±|A| padded so the trace doesn't touch the panel
    /// edges. A zero-amplitude point yields a small fixed range rather than a
    /// degenerate one.
    /// </summary>
    public static (double Min, double Max) VoltageRange(double amplitudeV)
    {
        double abs = Math.Abs(amplitudeV);
        double min = -abs;
        double max = abs;
        BodePlotGeometry.PadRange(ref min, ref max, fraction: 0.15, minPadding: 0.1);
        return (min, max);
    }

    /// <summary>Time axis range: [0, PeriodsShown·T] in seconds.</summary>
    public static (double Min, double Max) TimeRange(double frequencyHz) => (0, PeriodsShown * Period(frequencyHz));

    // ---- Time axis ------------------------------------------------------------

    /// <summary>
    /// Maps a time in seconds to pixel x on [xMin..xMax] anchored at
    /// [tMin..tMax]. (BodePlotGeometry.MapY can't be reused here: it maps with
    /// the second coordinate growing downward, which is right for SVG y but
    /// reversed for an x-axis.)
    /// </summary>
    public static double MapTimeX(double tSeconds, double tMin, double tMax, double xMin, double xMax)
    {
        if (tMax <= tMin)
        {
            return (xMin + xMax) / 2;
        }

        var t = (tSeconds - tMin) / (tMax - tMin);
        return xMin + t * (xMax - xMin);
    }

    // ---- Display formatting -----------------------------------------------------

    /// <summary>
    /// Formats a duration in seconds with the smallest suitable unit, e.g.
    /// "0", "500 µs", "1 ms" or "2 s". Uses Swedish decimal comma via
    /// BodePlotGeometry.FormatNumber.
    /// </summary>
    public static string FormatTime(double seconds)
    {
        if (seconds >= 1)
        {
            return $"{BodePlotGeometry.FormatNumber(seconds)} s";
        }

        if (seconds >= 1e-3)
        {
            return $"{BodePlotGeometry.FormatNumber(seconds * 1e3)} ms";
        }

        if (seconds >= 1e-6)
        {
            return $"{BodePlotGeometry.FormatNumber(seconds * 1e6)} µs";
        }

        if (seconds > 0)
        {
            return $"{BodePlotGeometry.FormatNumber(seconds * 1e9)} ns";
        }

        return "0";
    }

    private static double DegreesToRadians(double degrees) => degrees * Math.PI / 180.0;
}
