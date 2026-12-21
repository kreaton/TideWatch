using System.Text.Json.Serialization;

namespace TideWatch.Core;

public sealed record Settings
{
    public TidePreference Preference { get; init; } = TidePreference.Auto;
    public string? StationId { get; init; }
    public bool ChartDatum { get; init; }
    public bool Knots { get; init; }
    public GeoPoint? LastLocation { get; init; }
}

public sealed record StationCache(DateTimeOffset SavedAt, IReadOnlyList<TideStation> Stations);

/// <summary>Source generated serialisation, so it survives trimming in WebAssembly.</summary>
[JsonSourceGenerationOptions(UseStringEnumConverter = true)]
[JsonSerializable(typeof(Settings))]
[JsonSerializable(typeof(Dashboard))]
[JsonSerializable(typeof(StationCache))]
public sealed partial class CacheJson : JsonSerializerContext;
