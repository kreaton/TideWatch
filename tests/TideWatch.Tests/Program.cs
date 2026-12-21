// A dependency free test runner: `dotnet run --project tests/TideWatch.Tests`.
using System.Net;
using System.Text.Json;
using TideWatch.Core;
using TideWatch.Core.Sources;

var failed = 0;
var total = 0;
var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Copenhagen");

void Check(bool ok, string name)
{
    total++;
    if (ok) return;
    failed++;
    Console.WriteLine($"FAIL  {name}");
}

static DateTimeOffset T(string s) => DateTimeOffset.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
var t0 = T("2026-12-21T00:00:00Z");

// Geo
Check(Math.Abs(Geo.DistanceKm(new(55.6761, 12.5683), new(56.1629, 10.2039)) - 157) < 3, "Copenhagen to Aarhus is about 157 km");
Check(Geo.Compass(0) == "N" && Geo.Compass(359) == "N" && Geo.Compass(225) == "SW", "compass points");

// Extrema: a sine tide of 12.42 h sampled hourly, amplitude 80 cm
var sine = Enumerable.Range(0, 72).Select(h =>
    new LevelSample(t0.AddHours(h), 80 * Math.Sin(2 * Math.PI * h / 12.42))).ToList();
var found = Tides.FindExtrema(sine);
Check(found.Count is >= 11 and <= 12, $"sine gives 11 or 12 turning points, got {found.Count}");
Check(found[0].Kind == TideKind.High && Math.Abs((found[0].Time - t0).TotalHours - 3.105) < 0.1, "first high is refined to 03:06");
Check(Math.Abs(found[0].HeightCm - 80) < 1, "first high height");
Check(found.Zip(found.Skip(1)).All(p => p.First.Kind != p.Second.Kind), "highs and lows alternate");
var noisy = sine.Select((s, i) => s with { HeightCm = s.HeightCm + (i % 2 == 0 ? 1.5 : -1.5) }).ToList();
Check(Tides.FindExtrema(noisy).Count == found.Count, "small noise does not add turning points");
Check(Tides.FindExtrema(sine.Select(s => s with { HeightCm = 3 }).ToList()).Count == 0, "flat water has none");

Check(Tides.LevelAt([new(t0, 0), new(t0.AddHours(1), 10)], t0.AddMinutes(30)) == 5, "interpolation");
Check(Tides.LevelAt([new(t0, 0)], t0.AddHours(1)) is null, "outside the curve");

// Days across daylight saving time
var spring = new DateOnly(2027, 3, 28);
Check((LocalTime.StartOfDay(spring.AddDays(1), zone) - LocalTime.StartOfDay(spring, zone)).TotalHours == 23, "23 hour day");
Check(LocalTime.DateOf(T("2026-12-21T23:17:00Z"), zone) == new DateOnly(2026, 12, 22), "23:17 UTC is the next day in Denmark");

// Parsers, on records returned by the live services on 21 December 2026
var events = DmiClient.ParseEvents("""
{"features":[
 {"properties":{"predictionType":"maximum","predictionTime":"2026-12-21T10:32:00Z","value":76.9,"stationId":"25149"}},
 {"properties":{"predictionType":"minimum","predictionTime":"2026-12-21T04:17:00Z","value":-76.0,"stationId":"25149"}}]}
""");
Check(events.Count == 2 && events[0].Kind == TideKind.Low && events[1].HeightCm == 76.9, "DMI events are sorted and typed");

var curve = DmiClient.ParseCurve("""
{"features":[
 {"properties":{"predictionType":"10minutes","predictionTime":"2026-12-21T00:30:00Z","value":25.5}},
 {"properties":{"predictionType":"10minutes","predictionTime":"2026-12-21T00:00:00Z","value":38.8}}]}
""");
Check(curve[0].HeightCm == 38.8, "DMI curve is sorted by time");

var stations = DmiClient.ParseStations("""
{"features":[{"geometry":{"type":"Point","coordinates":[8.4397,55.4602]},
 "properties":{"country":"DNK","name":"Esbjerg Havn","lowAstronomicalTide":-120.8,"stationId":"25149"}}]}
""");
Check(stations is [{ Id: "25149", LatCm: -120.8 }] && stations[0].Position.Latitude == 55.4602, "station longitude and latitude order");

var forecast = DmiClient.ParseForecast("""
{"features":[{"properties":{"sea-mean-deviation":0.91166115,"step":"2026-12-21T10:00:00.000Z"}},
             {"properties":{"sea-mean-deviation":null,"step":"2026-12-21T11:00:00.000Z"}}]}
""");
Check(forecast.Count == 1 && Math.Abs(forecast[0].HeightCm - 91.17) < 0.01, "forecast in cm, land values skipped");

var (name, rows) = KartverketClient.Parse("""
<tide><locationdata><location name="Stavanger" code="SVG"/><reflevelcode>MSL</reflevelcode>
<data type="prediction" unit="cm"><waterlevel value="-8.4" time="2026-12-21T00:20:00+00:00" flag="low"/>
<waterlevel value="19.7" time="2026-12-21T06:40:00+00:00" flag="high"/></data></locationdata></tide>
""");
Check(name == "Stavanger" && rows.Count == 2 && rows[1] is { Cm: 19.7, Flag: "high" }, "Kartverket XML");
Check(KartverketClient.Parse("""<tide><locationdata><nodata info="none"/></locationdata></tide>""").Rows.Count == 0, "Kartverket no data");

var weather = OpenMeteoClient.ParseWeather("""
{"current":{"time":1797812100,"temperature_2m":4.8,"precipitation":0,"weather_code":3,"wind_speed_10m":1.5,"wind_direction_10m":48,"wind_gusts_10m":3.4},
 "hourly":{"time":[1797807600,1797811200],"temperature_2m":[4.7,null],"precipitation":[0,null],"precipitation_probability":[0,null],"weather_code":[3,null],"wind_speed_10m":[1.9,null],"wind_direction_10m":[30,null],"wind_gusts_10m":[4.4,null]},
 "daily":{"time":[1797807600],"weather_code":[51],"temperature_2m_max":[5.8],"temperature_2m_min":[4.6],"precipitation_sum":[0.1],"wind_speed_10m_max":[5.8],"wind_gusts_10m_max":[10.6],"wind_direction_10m_dominant":[149],"sunrise":[1797839537],"sunset":[1797864983]}}
""");
Check(weather.Current is { TemperatureC: 4.8 } && weather.Hourly.Count == 1 && weather.Days.Count == 1, "weather, gaps skipped");

// Model selection
Check(DmiClient.ModelsFor(new(55.46, 8.44)).First() == "dkss_ws", "Esbjerg uses the Wadden Sea model");
Check(DmiClient.ModelsFor(new(56.15, 10.22)).SequenceEqual(["dkss_idw", "dkss_nsbs"]), "Aarhus uses inner waters first");

// Display
var lat = new Display(zone, ChartDatum: true, Knots: true, LatCm: -120.8);
Check(lat.Cm(-76) == "+45 cm", "chart datum conversion");
Check(lat.Wind(10) == "19", "knots");
Check((lat with { ChartDatum = false }).Cm(-76) == "-76 cm", "mean sea level");

// Beaufort
Check(Display.Beaufort(0.2) == (0, "calm") && Display.Beaufort(5.4).Force == 3 && Display.Beaufort(5.5).Force == 4, "Beaufort edges");
Check(Display.Beaufort(33).Force == 12, "hurricane force");

// Astronomy
var cph = new GeoPoint(55.6761, 12.5683);
var solstice = new DateOnly(2026, 12, 21);
var sunCph = Astro.SunRiseSet(solstice, zone, cph);
string Hm(DateTimeOffset? t) => t is { } v ? TimeZoneInfo.ConvertTime(v, zone).ToString("HH:mm") : "-";
Check(sunCph.Rise is { } sr && Math.Abs((TimeZoneInfo.ConvertTime(sr, zone).TimeOfDay - new TimeSpan(8, 37, 0)).TotalMinutes) < 3, $"Copenhagen sunrise 08:37, got {Hm(sunCph.Rise)}");
Check(sunCph.Set is { } ss && Math.Abs((TimeZoneInfo.ConvertTime(ss, zone).TimeOfDay - new TimeSpan(15, 38, 0)).TotalMinutes) < 3, $"Copenhagen sunset 15:38, got {Hm(sunCph.Set)}");
var noonSun = Astro.Sun(T("2026-12-21T11:10:00Z"), cph);
Check(Math.Abs(noonSun.AltitudeDeg - 10.9) < 0.5 && Math.Abs(noonSun.AzimuthDeg - 180) < 3, $"sun at noon low in the south, got {noonSun}");
Check(Astro.SunRiseSet(solstice, zone, new(69.65, 18.96)).AlwaysDown, "polar night in Tromsø");
Check(Astro.SunRiseSet(new DateOnly(2027, 6, 21), zone, new(69.65, 18.96)).AlwaysUp, "midnight sun in Tromsø");
var full = Astro.Phase(T("2026-12-24T01:28:00Z"));
Check(Math.Abs(full.Phase - 0.5) < 0.01 && full.Illuminated > 0.99, $"full moon 24 December 2026, got {full}");
Check(Astro.PhaseName(full.Phase).Name == "Full moon" && Astro.PhaseName(Astro.Phase(T("2026-12-09T00:52:00Z")).Phase).Name == "New moon", "phase names");
var moonCph = Astro.MoonRiseSet(solstice, zone, cph);
Check(moonCph.Rise is not null && moonCph.Set is not null, "moon rises and sets in Copenhagen");

// Chart
var svg = ChartSvg.Render(new DateOnly(2026, 12, 21), lat, sine, [], found, t0.AddHours(12));
Check(svg.StartsWith("<svg") && svg.Contains("class=\"tide\"") && svg.Contains("class=\"now\""), "chart renders");
System.Xml.Linq.XDocument.Parse(svg);
Check(ChartSvg.Render(new DateOnly(2027, 6, 1), lat, sine, [], found, t0) == "", "no chart without data");

// Service: source selection, against a fake network
async Task<(Dashboard Result, List<string> Calls)> Run(GeoPoint at, Func<string, string?> answer)
{
    var fake = new Fake(answer);
    var http = new HttpClient(fake);
    var service = new TideService(new DmiClient(http), new KartverketClient(http), new OpenMeteoClient(http));
    var result = await service.LoadAsync(at, TidePreference.Auto, null, T("2026-12-21T00:30:00Z"), zone);
    return (result, fake.Calls);
}

string? Answers(string url) =>
    url.Contains("tidewaterstation") ? """{"features":[{"geometry":{"coordinates":[8.4397,55.4602]},"properties":{"country":"DNK","name":"Esbjerg Havn","lowAstronomicalTide":-120.8,"stationId":"25149"}}]}""" :
    url.Contains("minimum_maximum") ? """{"features":[{"properties":{"predictionType":"maximum","predictionTime":"2026-12-21T10:32:00Z","value":76.9}}]}""" :
    url.Contains("10minutes") ? """{"features":[{"properties":{"predictionTime":"2026-12-21T00:00:00Z","value":38.8}}]}""" :
    url.Contains("forecastedr") ? """{"features":[{"properties":{"sea-mean-deviation":0.5,"step":"2026-12-21T10:00:00Z"}}]}""" :
    url.Contains("kartverket") ? """<tide><locationdata><location name="Stavanger"/><data><waterlevel value="19.7" time="2026-12-21T06:40:00+00:00" flag="high"/></data></locationdata></tide>""" :
    url.Contains("marine") ? MarineJson() :
    null; // weather service down

static string MarineJson() => JsonSerializer.Serialize(new
{
    hourly = new
    {
        time = Enumerable.Range(0, 48).Select(h => 1797807600L + h * 3600),
        sea_level_height_msl = Enumerable.Range(0, 48).Select(h => Math.Round(Math.Sin(2 * Math.PI * h / 12.42), 3))
    }
});

var (dk, dkCalls) = await Run(new(55.47, 8.45), Answers);
Check(dk.Tide?.Source == TideSourceKind.Dmi && dk.Forecast?.Model == "dkss_ws", "Denmark uses DMI tide and forecast");
Check(dk.Weather is null && dk.Problems.Count == 1, "weather failure is reported, tides still shown");
Check(dkCalls.All(c => !c.Contains("marine")), "no model call in Denmark");

var (no, _) = await Run(new(58.97, 5.73), Answers);
Check(no.Tide is { Source: TideSourceKind.Kartverket, PlaceName: "Stavanger" }, "Norway uses Kartverket");

var (de, deCalls) = await Run(new(53.87, 8.71), Answers);
Check(de.Tide?.Source == TideSourceKind.Model && de.Tide.Events.Count > 3, "Germany uses the model and finds its tides");
Check(deCalls.All(c => !c.Contains("kartverket")), "Kartverket only asked for Norway");

var (dmiDown, _) = await Run(new(55.47, 8.45), u => u.Contains("dmi.dk") ? null : Answers(u));
Check(dmiDown.Tide?.Source == TideSourceKind.Model && dmiDown.Problems.Count >= 1, "falls back to the model if DMI is down");

// A harbour on a land cell: take the nearest sea cell from the model
static string Cells(string value, double lon) => $$$"""{"features":[{"geometry":{"coordinates":[{{{lon.ToString(System.Globalization.CultureInfo.InvariantCulture)}}},55.49]},"properties":{"sea-mean-deviation":{{{value}}},"step":"2026-12-21T00:00:00Z"}}]}""";
var (harbour, harbourCalls) = await Run(new(55.47, 8.45), u =>
    u.Contains("/cube?") ? Cells("0.19", 9.5206) :
    u.Contains("/position?") ? (u.Contains("POINT(9.5206") ? Cells("0.2", 9.5206) : Cells("null", 9.479)) :
    Answers(u));
Check(harbour.Forecast is { Samples.Count: 1 }, "land cell falls back to the nearest sea cell");
Check(harbourCalls.Count(c => c.Contains("/cube?")) == 1, "one cube request is enough");
var (inland, _) = await Run(new(55.47, 8.45), u => u.Contains("forecastedr") ? Cells("null", 9.479) : Answers(u));
Check(inland.Forecast is null && !inland.Problems.Any(p => p.StartsWith("Water level")), "no sea nearby is not an error");
var (edrDown, _) = await Run(new(55.47, 8.45), u => u.Contains("forecastedr") ? null : Answers(u));
Check(edrDown.Tide is not null && edrDown.Problems.Any(p => p.StartsWith("Water level")), "forecast outage is reported");

// Offline cache round trip
var json = JsonSerializer.Serialize(dk, CacheJson.Default.Dashboard);
var back = JsonSerializer.Deserialize(json, CacheJson.Default.Dashboard)!;
Check(back.Tide!.Events[0] == dk.Tide!.Events[0] && back.Forecast!.Samples.Count == 1, "dashboard survives the cache");

Console.WriteLine($"{total - failed}/{total} checks passed");
return failed == 0 ? 0 : 1;

sealed class Fake(Func<string, string?> answer) : HttpMessageHandler
{
    public List<string> Calls { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var url = request.RequestUri!.ToString();
        lock (Calls) Calls.Add(url);
        var body = answer(url);
        return Task.FromResult(body is null
            ? new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
            : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) });
    }
}
