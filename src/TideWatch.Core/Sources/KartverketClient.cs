using System.Globalization;
using System.Xml.Linq;

namespace TideWatch.Core.Sources;

/// <summary>Norwegian Mapping Authority tide API. Data licence: CC BY 4.0.</summary>
public sealed class KartverketClient(HttpClient http)
{
    private const string Api = "https://vannstand.kartverket.no/tideapi.php";

    public static bool MightCover(GeoPoint p) =>
        p.Latitude is >= 57.8 and <= 72 && p.Longitude is >= 4 and <= 32;

    /// <summary>Returns null when Kartverket has no data for the position.</summary>
    public async Task<TideData?> GetTidesAsync(GeoPoint p, DateTimeOffset from, DateTimeOffset to, CancellationToken ct = default)
    {
        string Url(string type) =>
            $"{Api}?tide_request=locationdata&lat={Http.Num(p.Latitude)}&lon={Http.Num(p.Longitude)}" +
            $"&datatype={type}&refcode=msl&lang=en&interval=10&dst=0&tzone=0" +
            $"&fromtime={Time(from)}&totime={Time(to)}";

        var tab = Http.GetStringAsync(http, Url("tab"), ct);
        var pre = Http.GetStringAsync(http, Url("pre"), ct);
        await Task.WhenAll(tab, pre);

        var (name, eventRows) = Parse(await tab);
        var (_, curveRows) = Parse(await pre);
        var events = eventRows.Where(r => r.Flag is "high" or "low")
            .Select(r => new TideEvent(r.Time, r.Cm, r.Flag == "high" ? TideKind.High : TideKind.Low))
            .OrderBy(e => e.Time).ToList();
        if (events.Count == 0) return null;

        return new TideData
        {
            Source = TideSourceKind.Kartverket,
            PlaceName = name ?? "Norway",
            Position = p,
            Events = events,
            Curve = curveRows.Select(r => new LevelSample(r.Time, r.Cm)).OrderBy(s => s.Time).ToList()
        };

        static string Time(DateTimeOffset t) => Uri.EscapeDataString(
            t.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture));
    }

    public static (string? Name, IReadOnlyList<(DateTimeOffset Time, double Cm, string Flag)> Rows) Parse(string xml)
    {
        var doc = XDocument.Parse(xml);
        var name = doc.Descendants("location").FirstOrDefault()?.Attribute("name")?.Value;
        var rows = doc.Descendants("waterlevel").Select(w => (
            Time: Http.ParseTime((string)w.Attribute("time")!),
            Cm: double.Parse((string)w.Attribute("value")!, CultureInfo.InvariantCulture),
            Flag: (string?)w.Attribute("flag") ?? "")).ToList();
        return (name, rows);
    }
}
