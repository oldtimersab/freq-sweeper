using System.Globalization;

namespace FreqSweeper.Components.Pages.Measurement;

/// <summary>
/// Pure coordinate math for the Bode plot (T3). No Blazor or other framework
/// dependencies so it can be unit-tested in isolation. The plot uses two
/// stacked panels sharing one log10 frequency x-axis: amplitude in dB on top
/// (left axis) and phase in degrees below (right axis), the classic Bode
/// layout, chosen over a single dual-axis panel so each trace has its own
/// y-scale and the traces never overlap.
/// </summary>
public static class BodePlotGeometry
{
    private static readonly CultureInfo SvSe = new("sv-SE");

    // ---- SVG canvas layout (viewBox units) --------------------------------

    public const double CanvasWidth = 900;
    public const double CanvasHeight = 560;
    public const double MarginLeft = 64;   // room for dB tick labels
    public const double MarginRight = 56;  // room for degree tick labels
    public const double MarginTop = 28;    // room for the panel unit label
    public const double PanelHeight = 210;
    public const double PanelGap = 48;     // vertical space between the panels

    public static double PlotLeft => MarginLeft;
    public static double PlotRight => CanvasWidth - MarginRight;
    public static double PlotWidth => PlotRight - PlotLeft;
    public static double AmpPanelTop => MarginTop;
    public static double AmpPanelBottom => MarginTop + PanelHeight;
    public static double PhasePanelTop => MarginTop + PanelHeight + PanelGap;
    public static double PhasePanelBottom => PhasePanelTop + PanelHeight;

    // ---- Frequency axis (log10) --------------------------------------------

    /// <summary>
    /// Log10 of a frequency in Hz. Non-positive values are clamped to a tiny
    /// positive floor so the math never throws or produces NaN.
    /// </summary>
    public static double Log10Frequency(double hz) => Math.Log10(Math.Max(hz, 1e-9));

    /// <summary>
    /// Maps a frequency in Hz to pixel x on [xMin..xMax] using log10
    /// coordinates anchored at the data range [fMinHz..fMaxHz].
    /// </summary>
    public static double MapX(double frequencyHz, double fMinHz, double fMaxHz, double xMin, double xMax)
    {
        if (fMaxHz <= fMinHz)
        {
            return (xMin + xMax) / 2;
        }

        var t = (Log10Frequency(frequencyHz) - Log10Frequency(fMinHz)) /
                (Log10Frequency(fMaxHz) - Log10Frequency(fMinHz));
        return xMin + t * (xMax - xMin);
    }

    /// <summary>
    /// Inverse of <see cref="MapX"/>: pixel x to frequency in Hz. Needed by the
    /// click-to-select feature (T5).
    /// </summary>
    public static double FrequencyAt(double x, double fMinHz, double fMaxHz, double xMin, double xMax)
    {
        if (xMax <= xMin)
        {
            return fMinHz;
        }

        var t = (x - xMin) / (xMax - xMin);
        var logF = Log10Frequency(fMinHz) + t * (Log10Frequency(fMaxHz) - Log10Frequency(fMinHz));
        return Math.Pow(10, logF);
    }

    /// <summary>
    /// Tick frequencies between fMinHz and fMaxHz (inclusive): every decade
    /// 10^k, plus the 2x and 5x sub-decade marks when the span is under three
    /// decades so narrow ranges still get a useful grid.
    /// </summary>
    public static List<double> FrequencyTicks(double fMinHz, double fMaxHz)
    {
        var ticks = new List<double>();
        if (fMinHz <= 0 || fMaxHz < fMinHz)
        {
            return ticks;
        }

        int kMin = (int)Math.Ceiling(Log10Frequency(fMinHz) - 1e-9);
        int kMax = (int)Math.Floor(Log10Frequency(fMaxHz) + 1e-9);
        bool includeSubDecades = Log10Frequency(fMaxHz / fMinHz) < 3;

        // Start one decade early: sub-decade marks of the decade below fMinHz
        // (e.g. 5x10^k) can still fall inside the range. Out-of-range
        // candidates are filtered by AddIfInRange.
        for (int k = kMin - 1; k <= kMax; k++)
        {
            double decade = Math.Pow(10, k);
            AddIfInRange(ticks, decade, fMinHz, fMaxHz);
            if (includeSubDecades)
            {
                AddIfInRange(ticks, 2 * decade, fMinHz, fMaxHz);
                AddIfInRange(ticks, 5 * decade, fMinHz, fMaxHz);
            }
        }

        return ticks.OrderBy(f => f).ToList();
    }

    private static void AddIfInRange(List<double> ticks, double candidate, double fMinHz, double fMaxHz)
    {
        // Epsilon so endpoints sitting exactly on a tick are included.
        if (candidate >= fMinHz * (1 - 1e-9) && candidate <= fMaxHz * (1 + 1e-9))
        {
            ticks.Add(candidate);
        }
    }

    // ---- Linear axes (dB, degrees) ------------------------------------------

    /// <summary>
    /// Maps a value on [min..max] to pixel y on [top..bottom]. SVG y grows
    /// downward, so the maximum value maps to the top.
    /// </summary>
    public static double MapY(double value, double min, double max, double top, double bottom)
    {
        if (max <= min)
        {
            return (top + bottom) / 2;
        }

        var t = (value - min) / (max - min);
        return bottom - t * (bottom - top);
    }

    /// <summary>
    /// "Nice" linear tick values covering [min..max]: the step is the first of
    /// 1, 2 or 5 x 10^n that yields at most roughly targetCount ticks, or
    /// fixedStep when supplied (e.g. 45 degrees on a Bode phase axis).
    /// Returns an empty list for zero-span ranges; callers are expected to pad
    /// the range first.
    /// </summary>
    public static List<double> LinearTicks(double min, double max, int targetCount = 6, double? fixedStep = null)
    {
        var ticks = new List<double>();
        if (max <= min)
        {
            return ticks;
        }

        double step = fixedStep ?? ComputeNiceStep(min, max, targetCount);
        double first = Math.Ceiling(min / step) * step;
        for (double value = first; value <= max + step * 1e-6; value += step)
        {
            ticks.Add(Math.Round(value, 9));
        }

        return ticks;
    }

    private static double ComputeNiceStep(double min, double max, int targetCount)
    {
        double rawStep = (max - min) / Math.Max(1, targetCount);
        double magnitude = Math.Pow(10, Math.Floor(Math.Log10(rawStep)));
        foreach (double multiplier in new[] { 1.0, 2.0, 5.0 })
        {
            if (rawStep <= multiplier * magnitude)
            {
                return multiplier * magnitude;
            }
        }

        return 10 * magnitude;
    }

    /// <summary>
    /// Clamps a log-frequency view window [min..max] to the full data extent
    /// [fullMin..fullMax]: the span is reduced if it exceeds the full span, and
    /// the window is shifted so it stays inside the extent. All values are in
    /// log10(Hz). Used by zoom/pan (T4).
    /// </summary>
    public static (double Min, double Max) ClampWindow(double min, double max, double fullMin, double fullMax)
    {
        double span = Math.Min(max - min, fullMax - fullMin);
        if (span < 0)
        {
            span = 0;
        }

        double clampedMin = Math.Clamp(min, fullMin, fullMax - span);
        return (clampedMin, clampedMin + span);
    }

    /// <summary>
    /// Expands [min..max] by a fraction of its span (at least minPadding) so
    /// the traces don't touch the panel edges.
    /// </summary>
    public static void PadRange(ref double min, ref double max, double fraction, double minPadding)
    {
        double pad = Math.Max((max - min) * fraction, minPadding);
        min -= pad;
        max += pad;
    }

    // ---- Conversions & display formatting ------------------------------------

    /// <summary>Linear gain V_out/V_in to decibels. Guards against non-positive gains.</summary>
    public static double ToDb(double linearGain) => 20 * Math.Log10(Math.Max(linearGain, 1e-9));

    /// <summary>Formats a frequency for display, e.g. "500 Hz" or "1 kHz".</summary>
    public static string FormatFrequency(double hz)
    {
        if (hz >= 1_000_000)
        {
            return $"{FormatNumber(hz / 1_000_000)} MHz";
        }

        if (hz >= 1_000)
        {
            return $"{FormatNumber(hz / 1_000)} kHz";
        }

        return $"{FormatNumber(hz)} Hz";
    }

    /// <summary>Formats a number with up to two decimals, Swedish decimal comma.</summary>
    public static string FormatNumber(double value) => value.ToString("0.##", SvSe);
}
