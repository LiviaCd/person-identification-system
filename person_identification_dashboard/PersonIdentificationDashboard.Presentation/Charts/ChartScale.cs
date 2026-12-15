namespace PersonIdentificationDashboard.Presentation.Charts;

/// <summary>
/// A count axis with round tick values: four equal steps (1, 2 or 5 times a power of ten)
/// from zero up to a ceiling that is never below the largest value.
/// </summary>
public sealed record ChartScale(int Max, IReadOnlyList<int> Ticks)
{
    private const int Intervals = 4;

    public static ChartScale For(int largestValue)
    {
        var step = NiceStep(Math.Max(largestValue, 1) / (double)Intervals);
        var ticks = Enumerable.Range(0, Intervals + 1).Select(i => i * step).ToList();
        return new ChartScale(step * Intervals, ticks);
    }

    /// <summary>Height of a value as a share of the axis, in percent.</summary>
    public double Percent(int value) => value * 100.0 / Max;

    private static int NiceStep(double raw)
    {
        if (raw <= 1)
        {
            return 1;
        }

        var magnitude = Math.Pow(10, Math.Floor(Math.Log10(raw)));
        var normalized = raw / magnitude;
        var nice = normalized <= 1 ? 1 : normalized <= 2 ? 2 : normalized <= 5 ? 5 : 10;
        return (int)(nice * magnitude);
    }
}
