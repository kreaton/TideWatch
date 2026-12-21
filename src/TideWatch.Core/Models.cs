namespace TideWatch.Core;

public readonly record struct GeoPoint(double Latitude, double Longitude);

public enum TideKind { High, Low }

/// <summary>A high or low water. Heights are centimetres relative to mean sea level.</summary>
public sealed record TideEvent(DateTimeOffset Time, double HeightCm, TideKind Kind);

/// <summary>One point on a water level curve, centimetres relative to mean sea level.</summary>
public sealed record LevelSample(DateTimeOffset Time, double HeightCm);

public sealed record TideStation(string Id, string Name, string Country, GeoPoint Position, double? LatCm);

public enum TideSourceKind
{
    /// <summary>Official astronomical prediction from DMI (Denmark, Faroes, Greenland).</summary>
    Dmi,
    /// <summary>Official astronomical prediction from Kartverket (Norway).</summary>
    Kartverket,
    /// <summary>Global ocean model (Open-Meteo). Includes weather effects; coarse near coasts.</summary>
    Model
}

public sealed record TideData
{
    public required TideSourceKind Source { get; init; }
    public required string PlaceName { get; init; }
    public required GeoPoint Position { get; init; }
    public string? StationId { get; init; }
    /// <summary>Lowest astronomical tide relative to mean sea level, for chart datum display.</summary>
    public double? LatCm { get; init; }
    public required IReadOnlyList<TideEvent> Events { get; init; }
    public required IReadOnlyList<LevelSample> Curve { get; init; }
}

/// <summary>Forecast water level including wind and air pressure (DMI storm surge model).</summary>
public sealed record SeaForecast(string Model, IReadOnlyList<LevelSample> Samples);

public sealed record WeatherPoint(
    DateTimeOffset Time, double TemperatureC, double PrecipitationMm, int? PrecipitationChance,
    int WeatherCode, double WindMs, double GustMs, double WindDirectionDeg);

public sealed record WeatherDay(
    DateTimeOffset Date, int WeatherCode, double MinC, double MaxC, double PrecipitationMm,
    double WindMaxMs, double GustMaxMs, double WindDirectionDeg,
    DateTimeOffset? Sunrise, DateTimeOffset? Sunset);

public sealed record Weather(WeatherPoint? Current, IReadOnlyList<WeatherPoint> Hourly, IReadOnlyList<WeatherDay> Days);

public sealed record Dashboard
{
    public required GeoPoint Location { get; init; }
    public required DateTimeOffset FetchedAt { get; init; }
    public TideData? Tide { get; init; }
    public SeaForecast? Forecast { get; init; }
    public Weather? Weather { get; init; }
    public IReadOnlyList<string> Problems { get; init; } = [];
}
