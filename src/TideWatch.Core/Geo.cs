namespace TideWatch.Core;

public static class Geo
{
    public static double DistanceKm(GeoPoint a, GeoPoint b)
    {
        const double r = 6371.0;
        static double Rad(double d) => d * Math.PI / 180.0;
        var dLat = Rad(b.Latitude - a.Latitude);
        var dLon = Rad(b.Longitude - a.Longitude);
        var h = Math.Pow(Math.Sin(dLat / 2), 2)
                + Math.Cos(Rad(a.Latitude)) * Math.Cos(Rad(b.Latitude)) * Math.Pow(Math.Sin(dLon / 2), 2);
        return 2 * r * Math.Asin(Math.Min(1, Math.Sqrt(h)));
    }

    public static IReadOnlyList<(TideStation Station, double Km)> Nearest(
        IEnumerable<TideStation> stations, GeoPoint from, int count) =>
        stations.Select(s => (Station: s, Km: DistanceKm(from, s.Position)))
            .OrderBy(x => x.Km).Take(count).ToList();

    private static readonly string[] Points =
        ["N", "NNE", "NE", "ENE", "E", "ESE", "SE", "SSE", "S", "SSW", "SW", "WSW", "W", "WNW", "NW", "NNW"];

    public static string Compass(double degrees) =>
        Points[(int)Math.Round((degrees % 360 + 360) % 360 / 22.5) % 16];
}
