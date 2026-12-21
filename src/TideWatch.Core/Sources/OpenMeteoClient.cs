using System.Text.Json;

namespace TideWatch.Core.Sources;

/// <summary>Open-Meteo weather and marine APIs. Free for non-commercial use, data CC BY 4.0.</summary>
public sealed class OpenMeteoClient(HttpClient http)
{
    private const string PointVars =
        "temperature_2m,precipitation,weather_code,wind_speed_10m,wind_direction_10m,wind_gusts_10m";

    public async Task<Weather> GetWeatherAsync(GeoPoint p, CancellationToken ct = default)
    {
        // DMI's own HARMONIE model around Denmark, Open-Meteo's best match elsewhere.
        var nearDenmark = p.Latitude is >= 53 and <= 59 && p.Longitude is >= 5 and <= 17;
        var url = "https://api.open-meteo.com/v1/forecast" +
                  $"?latitude={Http.Num(p.Latitude)}&longitude={Http.Num(p.Longitude)}" +
                  $"&current={PointVars}&hourly={PointVars},precipitation_probability" +
                  "&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_sum,wind_speed_10m_max," +
                  "wind_gusts_10m_max,wind_direction_10m_dominant,sunrise,sunset" +
                  "&wind_speed_unit=ms&timeformat=unixtime&timezone=auto&forecast_days=7" +
                  (nearDenmark ? "&models=dmi_seamless" : "");
        return ParseWeather(await Http.GetStringAsync(http, url, ct));
    }

    /// <summary>Modelled sea level. Returns null when the model has no sea near the point.</summary>
    public async Task<TideData?> GetSeaLevelAsync(GeoPoint p, CancellationToken ct = default)
    {
        var url = "https://marine-api.open-meteo.com/v1/marine" +
                  $"?latitude={Http.Num(p.Latitude)}&longitude={Http.Num(p.Longitude)}" +
                  "&hourly=sea_level_height_msl&timeformat=unixtime&timezone=UTC&past_days=1&forecast_days=8";
        var curve = ParseSeaLevel(await Http.GetStringAsync(http, url, ct));
        if (curve.Count < 24) return null;
        return new TideData
        {
            Source = TideSourceKind.Model,
            PlaceName = "Modelled sea level",
            Position = p,
            Curve = curve,
            Events = Tides.FindExtrema(curve)
        };
    }

    public static IReadOnlyList<LevelSample> ParseSeaLevel(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var list = new List<LevelSample>();
        if (!doc.RootElement.TryGetProperty("hourly", out var h)) return list;
        var times = h.GetProperty("time");
        var levels = h.GetProperty("sea_level_height_msl");
        for (var i = 0; i < times.GetArrayLength(); i++)
            if (levels[i].ValueKind == JsonValueKind.Number)
                list.Add(new LevelSample(Unix(times[i]), levels[i].GetDouble() * 100));
        return list;
    }

    public static Weather ParseWeather(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        WeatherPoint? current = null;
        if (root.TryGetProperty("current", out var c))
            current = Point(c, null);

        var hourly = new List<WeatherPoint>();
        if (root.TryGetProperty("hourly", out var h))
            for (var i = 0; i < h.GetProperty("time").GetArrayLength(); i++)
                if (Point(h, i) is { } wp) hourly.Add(wp);

        var days = new List<WeatherDay>();
        if (root.TryGetProperty("daily", out var d))
            for (var i = 0; i < d.GetProperty("time").GetArrayLength(); i++)
            {
                var max = Number(d, "temperature_2m_max", i);
                var min = Number(d, "temperature_2m_min", i);
                if (max is null || min is null) continue;
                days.Add(new WeatherDay(
                    Unix(d.GetProperty("time")[i]),
                    (int)(Number(d, "weather_code", i) ?? 0),
                    min.Value, max.Value,
                    Number(d, "precipitation_sum", i) ?? 0,
                    Number(d, "wind_speed_10m_max", i) ?? 0,
                    Number(d, "wind_gusts_10m_max", i) ?? 0,
                    Number(d, "wind_direction_10m_dominant", i) ?? 0,
                    Number(d, "sunrise", i) is { } up ? DateTimeOffset.FromUnixTimeSeconds((long)up) : null,
                    Number(d, "sunset", i) is { } down ? DateTimeOffset.FromUnixTimeSeconds((long)down) : null));
            }

        return new Weather(current, hourly, days);
    }

    private static WeatherPoint? Point(JsonElement block, int? i)
    {
        var temp = Number(block, "temperature_2m", i);
        var wind = Number(block, "wind_speed_10m", i);
        if (temp is null || wind is null) return null; // beyond the model's horizon
        var time = block.GetProperty("time");
        return new WeatherPoint(
            Unix(i is { } n ? time[n] : time),
            temp.Value,
            Number(block, "precipitation", i) ?? 0,
            Number(block, "precipitation_probability", i) is { } pp ? (int)pp : null,
            (int)(Number(block, "weather_code", i) ?? 0),
            wind.Value,
            Number(block, "wind_gusts_10m", i) ?? wind.Value,
            Number(block, "wind_direction_10m", i) ?? 0);
    }

    private static double? Number(JsonElement block, string name, int? i)
    {
        if (!block.TryGetProperty(name, out var v)) return null;
        if (i is { } n) v = v[n];
        return v.ValueKind == JsonValueKind.Number ? v.GetDouble() : null;
    }

    private static DateTimeOffset Unix(JsonElement e) => DateTimeOffset.FromUnixTimeSeconds(e.GetInt64());
}
