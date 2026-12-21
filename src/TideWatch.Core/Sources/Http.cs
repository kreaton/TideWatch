using System.Globalization;
using System.Text.Json;

namespace TideWatch.Core.Sources;

internal static class Http
{
    /// <summary>GET with one retry, because the free services occasionally drop a request.</summary>
    public static async Task<string> GetStringAsync(HttpClient http, string url, CancellationToken ct)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                using var response = await http.GetAsync(url, ct);
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadAsStringAsync(ct);
            }
            catch (HttpRequestException) when (attempt < 2)
            {
                await Task.Delay(700, ct);
            }
        }
    }

    public static async Task<JsonDocument> GetJsonAsync(HttpClient http, string url, CancellationToken ct) =>
        JsonDocument.Parse(await GetStringAsync(http, url, ct));

    public static string Num(double d) => d.ToString("0.####", CultureInfo.InvariantCulture);

    public static string Utc(DateTimeOffset t) =>
        t.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    public static DateTimeOffset ParseTime(string s) =>
        DateTimeOffset.Parse(s, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
}
