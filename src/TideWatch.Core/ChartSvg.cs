using System.Text;

namespace TideWatch.Core;

/// <summary>Draws one day of water level as SVG. Output holds only numbers and fixed text.</summary>
public static class ChartSvg
{
    private const double W = 360, H = 210, Left = 34, Right = 8, Top = 18, Bottom = 22;

    public static string Render(
        DateOnly day, Display display, IReadOnlyList<LevelSample> tide, IReadOnlyList<LevelSample> forecast,
        IReadOnlyList<TideEvent> events, DateTimeOffset now)
    {
        var start = LocalTime.StartOfDay(day, display.Zone);
        var end = LocalTime.StartOfDay(day.AddDays(1), display.Zone);
        var t = Window(tide, start, end);
        var f = Window(forecast, start, end);
        if (t.Count < 2 && f.Count < 2) return "";

        var values = t.Concat(f).Select(s => display.Height(s.HeightCm)).ToList();
        double min = values.Min(), max = values.Max();
        var step = NiceStep(Math.Max(max - min, 20) / 4);
        var lo = Math.Floor((min - step * 0.35) / step) * step;
        var hi = Math.Ceiling((max + step * 0.35) / step) * step;

        double X(DateTimeOffset at) => Left + (W - Left - Right) * ((at - start) / (end - start));
        double Y(double v) => Top + (H - Top - Bottom) * (1 - (v - lo) / (hi - lo));
        static string N(double d) => Display.N(d);

        var sb = new StringBuilder();
        sb.Append($"<svg viewBox=\"0 0 {N(W)} {N(H)}\" class=\"chart\" role=\"img\" aria-label=\"Water level curve for {Display.Day(day)}\">");

        for (var v = lo; v <= hi + step / 2; v += step)
        {
            var cls = Math.Abs(v) < 1e-9 ? "grid zero" : "grid";
            sb.Append($"<line class=\"{cls}\" x1=\"{N(Left)}\" x2=\"{N(W - Right)}\" y1=\"{N(Y(v))}\" y2=\"{N(Y(v))}\"/>");
            sb.Append($"<text class=\"axis\" x=\"{N(Left - 4)}\" y=\"{N(Y(v) + 3)}\" text-anchor=\"end\">{N(v)}</text>");
        }
        sb.Append($"<text class=\"axis\" x=\"2\" y=\"9\">cm</text>");

        for (var hour = 0; hour <= 24; hour += 6)
        {
            var at = hour == 24 ? end : LocalTime.StartOfDay(day, display.Zone).AddHours(hour);
            var anchor = hour == 0 ? "start" : hour == 24 ? "end" : "middle";
            sb.Append($"<line class=\"grid\" x1=\"{N(X(at))}\" x2=\"{N(X(at))}\" y1=\"{N(Top)}\" y2=\"{N(H - Bottom)}\"/>");
            sb.Append($"<text class=\"axis\" x=\"{N(X(at))}\" y=\"{N(H - 7)}\" text-anchor=\"{anchor}\">{hour:00}</text>");
        }

        void Line(IReadOnlyList<LevelSample> s, string cls)
        {
            if (s.Count < 2) return;
            sb.Append($"<polyline class=\"{cls}\" points=\"");
            foreach (var p in s) sb.Append($"{N(X(p.Time))},{N(Y(display.Height(p.HeightCm)))} ");
            sb.Append("\"/>");
        }
        Line(t, "tide");
        Line(f, "forecast");

        foreach (var e in events.Where(e => e.Time >= start && e.Time < end))
        {
            double x = X(e.Time), y = Y(display.Height(e.HeightCm));
            var labelY = e.Kind == TideKind.High ? y - 6 : y + 13;
            var lx = Math.Clamp(x, Left + 13, W - Right - 13);
            sb.Append($"<circle class=\"mark\" cx=\"{N(x)}\" cy=\"{N(y)}\" r=\"3\"/>");
            sb.Append($"<text class=\"label\" x=\"{N(lx)}\" y=\"{N(labelY)}\" text-anchor=\"middle\">{display.Time(e.Time)}</text>");
        }

        if (now >= start && now < end)
            sb.Append($"<line class=\"now\" x1=\"{N(X(now))}\" x2=\"{N(X(now))}\" y1=\"{N(Top)}\" y2=\"{N(H - Bottom)}\"/>");

        return sb.Append("</svg>").ToString();
    }

    // Includes the sample at the next midnight so the curve reaches the right edge.
    private static List<LevelSample> Window(IReadOnlyList<LevelSample> s, DateTimeOffset from, DateTimeOffset to) =>
        s.Where(x => x.Time >= from && x.Time <= to).ToList();

    public static double NiceStep(double raw)
    {
        var mag = Math.Pow(10, Math.Floor(Math.Log10(raw)));
        var n = raw / mag;
        return mag * (n <= 1 ? 1 : n <= 2 ? 2 : n <= 5 ? 5 : 10);
    }
}
