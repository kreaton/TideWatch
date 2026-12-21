using System.Text.Json;

namespace TideWatch.Core.Sources;

/// <summary>DMI Open Data. No API key is needed on opendataapi.dmi.dk. Data licence: CC BY 4.0.</summary>
public sealed class DmiClient(HttpClient http)
{
    private const string Ocean = "https://opendataapi.dmi.dk/v2/oceanObs/collections";
    private const string Edr = "https://opendataapi.dmi.dk/v1/forecastedr/collections";

    public async Task<IReadOnlyList<TideStation>> GetStationsAsync(CancellationToken ct = default) =>
        ParseStations(await Http.GetStringAsync(http, $"{Ocean}/tidewaterstation/items?limit=1000", ct));

    public async Task<TideData> GetTidesAsync(TideStation station, DateTimeOffset from, DateTimeOffset to, CancellationToken ct = default)
    {
        var query = $"{Ocean}/tidewater/items?stationId={Uri.EscapeDataString(station.Id)}&datetime={Http.Utc(from)}/{Http.Utc(to)}";
        var events = Http.GetStringAsync(http, query + "&predictionType=minimum_maximum&limit=1000", ct);
        var curve = Http.GetStringAsync(http, query + "&predictionType=10minutes&limit=5000", ct);
        await Task.WhenAll(events, curve);

        var data = new TideData
        {
            Source = TideSourceKind.Dmi,
            PlaceName = station.Name,
            Position = station.Position,
            StationId = station.Id,
            LatCm = station.LatCm,
            Events = ParseEvents(await events),
            Curve = ParseCurve(await curve)
        };
        if (data.Curve.Count == 0 && data.Events.Count == 0)
            throw new InvalidDataException($"DMI has no tide predictions for {station.Name} in this period.");
        return data;
    }

    /// <summary>
    /// Forecast water level from the DKSS storm surge model, trying the most detailed model that
    /// covers the point first. Harbours such as Kolding and Horsens fall on a land cell, so the
    /// nearest sea cell is used then. Returns null when there is no sea cell close by.
    /// </summary>
    public async Task<SeaForecast?> GetSeaForecastAsync(GeoPoint p, DateTimeOffset now, CancellationToken ct = default)
    {
        HttpRequestException? failure = null;
        var answered = false;
        foreach (var model in ModelsFor(p))
        {
            try
            {
                var samples = await PointAsync(model, p, ct);
                answered = true;
                if (samples.Count == 0 && await NearestSeaCellAsync(model, p, now, ct) is { } cell)
                    samples = await PointAsync(model, cell, ct);
                if (samples.Count > 0) return new SeaForecast(model, samples);
            }
            catch (HttpRequestException e)
            {
                failure = e; // Outside this model's grid, or the service is down: try the next one.
            }
        }
        if (!answered && failure is not null) throw failure;
        return null;
    }

    private async Task<IReadOnlyList<LevelSample>> PointAsync(string model, GeoPoint p, CancellationToken ct)
    {
        var url = $"{Edr}/{model}/position?coords=POINT({Http.Num(p.Longitude)}%20{Http.Num(p.Latitude)})" +
                  "&parameter-name=sea-mean-deviation&crs=crs84&f=GeoJSON";
        return ParseForecast(await Http.GetStringAsync(http, url, ct));
    }

    private async Task<GeoPoint?> NearestSeaCellAsync(string model, GeoPoint p, DateTimeOffset now, CancellationToken ct)
    {
        // A box of roughly 5 km each way, one time step, to keep the download small.
        var hour = Http.Utc(new DateTimeOffset(now.UtcDateTime.Date.AddHours(now.UtcDateTime.Hour), TimeSpan.Zero));
        var url = $"{Edr}/{model}/cube?bbox={Http.Num(p.Longitude - 0.08)},{Http.Num(p.Latitude - 0.045)}," +
                  $"{Http.Num(p.Longitude + 0.08)},{Http.Num(p.Latitude + 0.045)}" +
                  $"&parameter-name=sea-mean-deviation&crs=crs84&f=GeoJSON&datetime={hour}/{hour}";
        return NearestWetCell(await Http.GetStringAsync(http, url, ct), p);
    }

    public static GeoPoint? NearestWetCell(string json, GeoPoint from)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("features", out var features)) return null;
        return features.EnumerateArray()
            .Where(f => f.GetProperty("properties").TryGetProperty("sea-mean-deviation", out var v)
                        && v.ValueKind == JsonValueKind.Number)
            .Select(f => f.GetProperty("geometry").GetProperty("coordinates"))
            .Select(c => (GeoPoint?)new GeoPoint(c[1].GetDouble(), c[0].GetDouble()))
            .OrderBy(c => Geo.DistanceKm(from, c!.Value))
            .FirstOrDefault();
    }

    public static IEnumerable<string> ModelsFor(GeoPoint p)
    {
        bool In(double s, double n, double w, double e) =>
            p.Latitude >= s && p.Latitude <= n && p.Longitude >= w && p.Longitude <= e;

        if (In(54.7, 55.75, 7.9, 9.0)) yield return "dkss_ws";      // Wadden Sea
        if (In(56.4, 57.2, 8.1, 10.4)) yield return "dkss_lf";      // Limfjord
        if (In(53.6, 57.59, 9.35, 14.82)) yield return "dkss_idw";  // inner Danish waters
        if (In(48.6, 65.8, -4.1, 30.2)) yield return "dkss_nsbs";   // North Sea and Baltic
    }

    public static IReadOnlyList<TideStation> ParseStations(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var list = new List<TideStation>();
        foreach (var f in doc.RootElement.GetProperty("features").EnumerateArray())
        {
            var p = f.GetProperty("properties");
            var c = f.GetProperty("geometry").GetProperty("coordinates");
            double? lat = p.TryGetProperty("lowAstronomicalTide", out var l) && l.ValueKind == JsonValueKind.Number
                ? l.GetDouble() : null;
            list.Add(new TideStation(
                p.GetProperty("stationId").GetString()!,
                p.GetProperty("name").GetString()!,
                p.GetProperty("country").GetString() ?? "",
                new GeoPoint(c[1].GetDouble(), c[0].GetDouble()),
                lat));
        }
        return list;
    }

    public static IReadOnlyList<TideEvent> ParseEvents(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var list = new List<TideEvent>();
        foreach (var f in doc.RootElement.GetProperty("features").EnumerateArray())
        {
            var p = f.GetProperty("properties");
            var type = p.GetProperty("predictionType").GetString();
            if (type is not ("minimum" or "maximum")) continue;
            list.Add(new TideEvent(
                Http.ParseTime(p.GetProperty("predictionTime").GetString()!),
                p.GetProperty("value").GetDouble(),
                type == "maximum" ? TideKind.High : TideKind.Low));
        }
        return list.OrderBy(e => e.Time).ToList();
    }

    public static IReadOnlyList<LevelSample> ParseCurve(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var list = new List<LevelSample>();
        foreach (var f in doc.RootElement.GetProperty("features").EnumerateArray())
        {
            var p = f.GetProperty("properties");
            list.Add(new LevelSample(
                Http.ParseTime(p.GetProperty("predictionTime").GetString()!),
                p.GetProperty("value").GetDouble()));
        }
        return list.OrderBy(e => e.Time).ToList(); // the API does not return them in order
    }

    /// <summary>Values are metres; land cells come back as null and are skipped.</summary>
    public static IReadOnlyList<LevelSample> ParseForecast(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var list = new List<LevelSample>();
        if (!doc.RootElement.TryGetProperty("features", out var features)) return list;
        foreach (var f in features.EnumerateArray())
        {
            var p = f.GetProperty("properties");
            if (!p.TryGetProperty("sea-mean-deviation", out var v) || v.ValueKind != JsonValueKind.Number) continue;
            list.Add(new LevelSample(Http.ParseTime(p.GetProperty("step").GetString()!), v.GetDouble() * 100));
        }
        return list.OrderBy(e => e.Time).ToList();
    }
}
