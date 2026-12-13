namespace FreqSweeper.Data.Seeding;

/// <summary>
/// Pure, static generator of ideal second-order low-pass filter frequency-sweep
/// data. Has no database or framework dependencies so it can be unit-tested in
/// isolation. Used by the Development-only mock measurement seeder to create
/// realistic sweep results without a physical RTB22.
/// </summary>
public static class LowPassSweepGenerator
{
    /// <summary>
    /// One generated sweep point. <see cref="OutputVoltage"/> is the gain
    /// V_out/V_in (assuming a 1 V input signal) and <see cref="Phase"/> is in
    /// degrees, matching how <c>FrequencySweepPoint</c> stores measured values.
    /// </summary>
    public sealed record SweepPoint(double Frequency, double OutputVoltage, double Phase);

    /// <summary>
    /// Generates <paramref name="pointCount"/> log-spaced sweep points between
    /// <paramref name="startFrequencyHz"/> and <paramref name="stopFrequencyHz"/>
    /// (both inclusive) for a second-order low-pass filter with cutoff frequency
    /// <paramref name="cutoffFrequencyHz"/> and quality factor
    /// <paramref name="qualityFactor"/>.
    /// </summary>
    /// <remarks>
    /// Uses the standard transfer-function magnitude and phase:
    /// gain(f) = 1 / sqrt((1-(f/fc)^2)^2 + (Q*f/fc)^2)
    /// phase(f) = -atan2(Q*f/fc, 1-(f/fc)^2), converted to degrees.
    /// </remarks>
    public static IReadOnlyList<SweepPoint> Generate(
        double startFrequencyHz,
        double stopFrequencyHz,
        int pointCount,
        double cutoffFrequencyHz,
        double qualityFactor)
    {
        if (startFrequencyHz <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(startFrequencyHz), "Start frequency must be greater than zero.");
        if (stopFrequencyHz < startFrequencyHz)
            throw new ArgumentOutOfRangeException(
                nameof(stopFrequencyHz), "Stop frequency must be at least the start frequency.");
        if (pointCount < 2)
            throw new ArgumentOutOfRangeException(
                nameof(pointCount), "At least two points are required.");
        if (cutoffFrequencyHz <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(cutoffFrequencyHz), "Cutoff frequency must be greater than zero.");
        if (qualityFactor < 0)
            throw new ArgumentOutOfRangeException(
                nameof(qualityFactor), "Quality factor must be non-negative.");

        var points = new List<SweepPoint>(pointCount);
        double logSpan = Math.Log(stopFrequencyHz / startFrequencyHz);

        for (int i = 0; i < pointCount; i++)
        {
            // Log-spaced frequency: f(i) = start * (stop/start)^(i/(n-1)).
            double t = (double)i / (pointCount - 1);
            double f = startFrequencyHz * Math.Exp(t * logSpan);

            double x = f / cutoffFrequencyHz;
            double realPart = 1.0 - x * x;
            double imagPart = qualityFactor * x;

            double gain = 1.0 / Math.Sqrt(realPart * realPart + imagPart * imagPart);
            double phaseDegrees = -Math.Atan2(imagPart, realPart) * 180.0 / Math.PI;

            points.Add(new SweepPoint(f, gain, phaseDegrees));
        }

        return points;
    }
}
