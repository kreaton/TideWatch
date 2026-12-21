using System.Globalization;

namespace TideWatch.Core;

/// <summary>Formatting shared by the views. Always invariant culture and 24 hour clock.</summary>
public sealed record Display(TimeZoneInfo Zone, bool ChartDatum, bool Knots, double? LatCm)
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public bool UsesChartDatum => ChartDatum && LatCm is not null;
    public string Datum => UsesChartDatum ? "LAT (chart datum)" : "mean sea level";

    /// <summary>Converts a height relative to MSL to the selected reference.</summary>
    public double Height(double mslCm) => UsesChartDatum ? mslCm - LatCm!.Value : mslCm;

    public string Cm(double mslCm)
    {
        var v = (int)Math.Round(Height(mslCm), MidpointRounding.AwayFromZero);
        return (v > 0 ? "+" : "") + v.ToString(Inv) + " cm";
    }

    public DateTimeOffset Local(DateTimeOffset t) => TimeZoneInfo.ConvertTime(t, Zone);
    public DateOnly Date(DateTimeOffset t) => LocalTime.DateOf(t, Zone);
    public string Time(DateTimeOffset t) => Local(t).ToString("HH:mm", Inv);
    public static string Day(DateOnly d) => d.ToString("ddd d MMM", Inv);
    public string WindUnit => Knots ? "kn" : "m/s";
    public string Wind(double ms) => Math.Round(Knots ? ms * 1.943844 : ms).ToString(Inv);
    private static readonly (double Below, string Name)[] BeaufortScale =
    [
        (0.5, "calm"), (1.6, "light air"), (3.4, "light breeze"), (5.5, "gentle breeze"), (8.0, "moderate breeze"),
        (10.8, "fresh breeze"), (13.9, "strong breeze"), (17.2, "near gale"), (20.8, "gale"), (24.5, "strong gale"),
        (28.5, "storm"), (32.7, "violent storm"), (double.MaxValue, "hurricane force")
    ];

    /// <summary>Beaufort force for a wind speed in m/s (10 minute mean at 10 m).</summary>
    public static (int Force, string Name) Beaufort(double ms)
    {
        var i = Array.FindIndex(BeaufortScale, b => ms < b.Below);
        return (i, BeaufortScale[i].Name);
    }

    public static string BeaufortText(double ms) => Beaufort(ms) is var (f, n) ? $"Beaufort {f}, {n}" : "";

    /// <summary>Degrees above the horizon, rounded.</summary>
    public static string Deg(double d) => ((int)Math.Round(d, MidpointRounding.AwayFromZero)).ToString(Inv) + "°";

    public static string Temp(double c) => Math.Round(c).ToString(Inv) + "°";
    public static string Mm(double mm) => mm < 0.05 ? "0" : mm.ToString("0.0", Inv);
    public static string N(double d) => d.ToString("0.#", Inv);

    public static (string Icon, string Text) Sky(int code) => code switch
    {
        0 => ("☀️", "Clear"),
        1 => ("🌤️", "Mostly clear"),
        2 => ("⛅", "Partly cloudy"),
        3 => ("☁️", "Overcast"),
        45 or 48 => ("🌫️", "Fog"),
        >= 51 and <= 57 => ("🌦️", "Drizzle"),
        >= 61 and <= 67 => ("🌧️", "Rain"),
        >= 71 and <= 77 => ("🌨️", "Snow"),
        >= 80 and <= 82 => ("🌧️", "Showers"),
        85 or 86 => ("🌨️", "Snow showers"),
        >= 95 => ("⛈️", "Thunderstorm"),
        _ => ("•", "Unknown")
    };
}
