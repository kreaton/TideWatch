using TideWatch.Core.Sources;

namespace TideWatch.Core;

/// <summary>What the user wants tides for.</summary>
public enum TidePreference { Auto, Station, Model }

public sealed class TideService(DmiClient dmi, KartverketClient norway, OpenMeteoClient openMeteo)
{
    /// <summary>Beyond this distance a DMI station says little about the user's water.</summary>
    public const double MaxStationKm = 60;

    private IReadOnlyList<TideStation>? _stations;

    /// <summary>The station list, once loaded. It can be preset from a local cache.</summary>
    public IReadOnlyList<TideStation>? Stations
    {
        get => _stations;
        set => _stations = value;
    }

    public async Task<IReadOnlyList<TideStation>> GetStationsAsync(CancellationToken ct = default) =>
        _stations ??= await dmi.GetStationsAsync(ct);

    public async Task<Dashboard> LoadAsync(
        GeoPoint location, TidePreference preference, string? stationId,
        DateTimeOffset now, TimeZoneInfo zone, CancellationToken ct = default)
    {
        var today = LocalTime.DateOf(now, zone);
        var from = LocalTime.StartOfDay(today.AddDays(-1), zone);
        var to = LocalTime.StartOfDay(today.AddDays(8), zone);
        var problems = new List<string>();

        var weatherTask = Attempt(() => openMeteo.GetWeatherAsync(location, ct), "Weather forecast", problems);
        var tide = await LoadTideAsync(location, preference, stationId, from, to, problems, ct);

        SeaForecast? forecast = null;
        if (tide is { Source: TideSourceKind.Dmi })
            forecast = await Attempt(() => dmi.GetSeaForecastAsync(tide.Position, now, ct), "Water level forecast", problems);

        return new Dashboard
        {
            Location = location,
            FetchedAt = now,
            Tide = tide,
            Forecast = forecast,
            Weather = await weatherTask,
            Problems = problems
        };
    }

    private async Task<TideData?> LoadTideAsync(
        GeoPoint location, TidePreference preference, string? stationId,
        DateTimeOffset from, DateTimeOffset to, List<string> problems, CancellationToken ct)
    {
        if (preference == TidePreference.Model)
            return await Model();

        var stations = await Attempt(() => GetStationsAsync(ct), "DMI station list", problems) ?? [];

        if (preference == TidePreference.Station && stations.FirstOrDefault(s => s.Id == stationId) is { } chosen)
            return await Attempt(() => dmi.GetTidesAsync(chosen, from, to, ct), "DMI tides", problems);

        var nearest = Geo.Nearest(stations, location, 1);
        if (nearest.Count == 1 && nearest[0].Km <= MaxStationKm)
        {
            var station = nearest[0].Station;
            if (await Attempt(() => dmi.GetTidesAsync(station, from, to, ct), "DMI tides", problems) is { } danish)
                return danish;
        }

        if (KartverketClient.MightCover(location) &&
            await Attempt(() => norway.GetTidesAsync(location, from, to, ct), "Kartverket tides", problems) is { } norwegian)
            return norwegian;

        var model = await Model();
        if (model is null && problems.Count == 0)
            problems.Add("No sea level data near this position. Pick a station from the list.");
        return model;

        Task<TideData?> Model() =>
            Attempt(() => openMeteo.GetSeaLevelAsync(location, ct), "Sea level model", problems);
    }

    /// <summary>One failing service must not blank the whole screen.</summary>
    private static async Task<T?> Attempt<T>(Func<Task<T>> action, string what, List<string> problems)
    {
        try
        {
            return await action();
        }
        catch (Exception e) when (e is HttpRequestException or System.Text.Json.JsonException or System.Xml.XmlException
                                      or InvalidDataException or KeyNotFoundException or InvalidOperationException
                                      or FormatException or TaskCanceledException)
        {
            lock (problems) problems.Add($"{what} unavailable right now.");
            return default;
        }
    }
}
