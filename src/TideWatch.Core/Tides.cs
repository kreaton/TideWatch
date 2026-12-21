namespace TideWatch.Core;

public static class Tides
{
    /// <summary>
    /// Finds high and low waters in an evenly sampled curve. A turning point only counts once the
    /// level has moved back by at least <paramref name="minSwingCm"/>, which filters out model noise.
    /// Time and height are refined with a parabola through the three samples around the peak.
    /// </summary>
    public static IReadOnlyList<TideEvent> FindExtrema(IReadOnlyList<LevelSample> s, double minSwingCm = 5)
    {
        var result = new List<TideEvent>();
        if (s.Count < 3) return result;

        int maxI = 0, minI = 0;
        var direction = 0; // +1 rising (looking for a high), -1 falling, 0 not yet known
        for (var i = 1; i < s.Count; i++)
        {
            if (s[i].HeightCm > s[maxI].HeightCm) maxI = i;
            if (s[i].HeightCm < s[minI].HeightCm) minI = i;

            if (direction >= 0 && s[maxI].HeightCm - s[i].HeightCm >= minSwingCm)
            {
                // A peak on the very first sample is only the edge of the data.
                if (maxI > 0) result.Add(Refine(s, maxI, TideKind.High));
                direction = -1;
                minI = i;
            }
            else if (direction <= 0 && s[i].HeightCm - s[minI].HeightCm >= minSwingCm)
            {
                if (minI > 0) result.Add(Refine(s, minI, TideKind.Low));
                direction = 1;
                maxI = i;
            }
        }
        return result;
    }

    private static TideEvent Refine(IReadOnlyList<LevelSample> s, int i, TideKind kind)
    {
        if (i <= 0 || i >= s.Count - 1) return new(s[i].Time, s[i].HeightCm, kind);
        double a = s[i - 1].HeightCm, b = s[i].HeightCm, c = s[i + 1].HeightCm;
        var denom = a - 2 * b + c;
        if (Math.Abs(denom) < 1e-9) return new(s[i].Time, b, kind);
        var offset = Math.Clamp(0.5 * (a - c) / denom, -0.5, 0.5);
        var step = (s[i + 1].Time - s[i - 1].Time) / 2;
        return new(s[i].Time + step * offset, b - 0.25 * (a - c) * offset, kind);
    }

    /// <summary>Linear interpolation; null outside the curve.</summary>
    public static double? LevelAt(IReadOnlyList<LevelSample> s, DateTimeOffset time)
    {
        if (s.Count == 0 || time < s[0].Time || time > s[^1].Time) return null;
        for (var i = 1; i < s.Count; i++)
        {
            if (s[i].Time < time) continue;
            var span = (s[i].Time - s[i - 1].Time).TotalSeconds;
            if (span <= 0) return s[i].HeightCm;
            var f = (time - s[i - 1].Time).TotalSeconds / span;
            return s[i - 1].HeightCm + f * (s[i].HeightCm - s[i - 1].HeightCm);
        }
        return s[0].HeightCm;
    }

    /// <summary>Largest minus smallest level in the window.</summary>
    public static double? RangeCm(IReadOnlyList<LevelSample> s, DateTimeOffset from, DateTimeOffset to)
    {
        var window = s.Where(x => x.Time >= from && x.Time < to).Select(x => x.HeightCm).ToList();
        return window.Count == 0 ? null : window.Max() - window.Min();
    }
}
