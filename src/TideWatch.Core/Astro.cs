namespace TideWatch.Core;

/// <summary>Where a body is in the sky. Altitude in degrees above the horizon, azimuth in degrees from north, clockwise.</summary>
public readonly record struct SkyPosition(double AltitudeDeg, double AzimuthDeg);

/// <summary>Moon phase: Phase runs 0 (new) → 0.25 (first quarter) → 0.5 (full) → 0.75 (last quarter) → 1.</summary>
public readonly record struct MoonPhase(double Phase, double Illuminated);

/// <summary>Rise and set in one local day. Null when it does not happen that day.</summary>
public sealed record RiseSet(DateTimeOffset? Rise, DateTimeOffset? Set, bool AlwaysUp, bool AlwaysDown);

/// <summary>
/// Sun and moon positions, rise and set and moon phase. Low precision formulas
/// (Astronomical Almanac / Meeus, as used by suncalc): about a minute for the sun, a few minutes for the moon.
/// </summary>
public static class Astro
{
    private const double Rad = Math.PI / 180;
    private const double Obliquity = Rad * 23.4397;

    private static double Days(DateTimeOffset t) => (t.UtcDateTime - new DateTime(2000, 1, 1, 12, 0, 0, DateTimeKind.Utc)).TotalDays;

    private static double RightAscension(double l, double b) =>
        Math.Atan2(Math.Sin(l) * Math.Cos(Obliquity) - Math.Tan(b) * Math.Sin(Obliquity), Math.Cos(l));

    private static double Declination(double l, double b) =>
        Math.Asin(Math.Sin(b) * Math.Cos(Obliquity) + Math.Cos(b) * Math.Sin(Obliquity) * Math.Sin(l));

    private static double SiderealTime(double d, double lw) => Rad * (280.16 + 360.9856235 * d) - lw;

    private static (double Ra, double Dec, double Lon) SunCoords(double d)
    {
        var m = Rad * (357.5291 + 0.98560028 * d);
        var c = Rad * (1.9148 * Math.Sin(m) + 0.02 * Math.Sin(2 * m) + 0.0003 * Math.Sin(3 * m));
        var l = m + c + Rad * 102.9372 + Math.PI;
        return (RightAscension(l, 0), Declination(l, 0), l);
    }

    private static (double Ra, double Dec, double DistKm, double Lon) MoonCoords(double d)
    {
        var l0 = Rad * (218.316 + 13.176396 * d);
        var m = Rad * (134.963 + 13.064993 * d);
        var f = Rad * (93.272 + 13.229350 * d);
        var e = Rad * (297.850 + 12.190749 * d); // mean elongation
        var ms = Rad * (357.529 + 0.98560028 * d); // sun's mean anomaly
        // The largest periodic terms (Meeus ch. 47): equation of centre, evection, variation, annual equation.
        var l = l0 + Rad * (6.289 * Math.Sin(m) + 1.274 * Math.Sin(2 * e - m) + 0.658 * Math.Sin(2 * e)
                            + 0.214 * Math.Sin(2 * m) - 0.186 * Math.Sin(ms) - 0.114 * Math.Sin(2 * f));
        var b = Rad * (5.128 * Math.Sin(f) + 0.281 * Math.Sin(m + f) + 0.278 * Math.Sin(m - f) + 0.173 * Math.Sin(2 * e - f));
        var dist = 385001 - 20905 * Math.Cos(m) - 3699 * Math.Cos(2 * e - m) - 2956 * Math.Cos(2 * e);
        return (RightAscension(l, b), Declination(l, b), dist, l);
    }

    private static SkyPosition Horizontal(double d, GeoPoint at, double ra, double dec)
    {
        var phi = Rad * at.Latitude;
        var h = SiderealTime(d, Rad * -at.Longitude) - ra;
        var alt = Math.Asin(Math.Sin(phi) * Math.Sin(dec) + Math.Cos(phi) * Math.Cos(dec) * Math.Cos(h));
        var az = Math.Atan2(Math.Sin(h), Math.Cos(h) * Math.Sin(phi) - Math.Tan(dec) * Math.Cos(phi));
        return new(alt / Rad, ((az / Rad + 180) % 360 + 360) % 360);
    }

    /// <summary>Position of the sun's centre, without refraction.</summary>
    public static SkyPosition Sun(DateTimeOffset t, GeoPoint at)
    {
        var d = Days(t);
        var (ra, dec, _) = SunCoords(d);
        return Horizontal(d, at, ra, dec);
    }

    /// <summary>Position of the moon's centre as seen from the surface (parallax applied), without refraction.</summary>
    public static SkyPosition Moon(DateTimeOffset t, GeoPoint at)
    {
        var d = Days(t);
        var (ra, dec, dist, _) = MoonCoords(d);
        var p = Horizontal(d, at, ra, dec);
        var parallax = Math.Asin(6378.14 / dist);
        return p with { AltitudeDeg = p.AltitudeDeg - parallax / Rad * Math.Cos(p.AltitudeDeg * Rad) };
    }

    public static MoonPhase Phase(DateTimeOffset t)
    {
        var d = Days(t);
        var s = SunCoords(d);
        var m = MoonCoords(d);
        // Phase from the difference in ecliptic longitude, lit fraction from the true sun–moon angle.
        var phase = ((m.Lon - s.Lon) / (2 * Math.PI) % 1 + 1) % 1;
        const double sunDist = 149598000;
        var phi = Math.Acos(Math.Clamp(Math.Sin(s.Dec) * Math.Sin(m.Dec) + Math.Cos(s.Dec) * Math.Cos(m.Dec) * Math.Cos(s.Ra - m.Ra), -1, 1));
        var inc = Math.Atan2(sunDist * Math.Sin(phi), m.DistKm - sunDist * Math.Cos(phi));
        return new(phase, (1 + Math.Cos(inc)) / 2);
    }

    public static (string Icon, string Name) PhaseName(double phase) => phase switch
    {
        < 0.0339 or > 0.9661 => ("🌑", "New moon"),
        < 0.2161 => ("🌒", "Waxing crescent"),
        < 0.2839 => ("🌓", "First quarter"),
        < 0.4661 => ("🌔", "Waxing gibbous"),
        < 0.5339 => ("🌕", "Full moon"),
        < 0.7161 => ("🌖", "Waning gibbous"),
        < 0.7839 => ("🌗", "Last quarter"),
        _ => ("🌘", "Waning crescent")
    };

    // Upper limb on the horizon: standard refraction (34') plus semi diameter (about 16' for both,
    // the moon's parallax is already in Moon()).
    private const double Horizon = -0.833;

    public static RiseSet SunRiseSet(DateOnly day, TimeZoneInfo zone, GeoPoint at) =>
        Crossings(day, zone, t => Sun(t, at).AltitudeDeg - Horizon);

    public static RiseSet MoonRiseSet(DateOnly day, TimeZoneInfo zone, GeoPoint at) =>
        Crossings(day, zone, t => Moon(t, at).AltitudeDeg - Horizon);

    // Samples every 10 minutes and refines each sign change by bisection.
    private static RiseSet Crossings(DateOnly day, TimeZoneInfo zone, Func<DateTimeOffset, double> f)
    {
        var start = LocalTime.StartOfDay(day, zone);
        var end = LocalTime.StartOfDay(day.AddDays(1), zone);
        DateTimeOffset? rise = null, set = null;
        bool up = false, down = false;
        var t0 = start;
        var v0 = f(t0);
        if (v0 > 0) up = true; else down = true;
        while (t0 < end)
        {
            var t1 = t0.AddMinutes(10) < end ? t0.AddMinutes(10) : end;
            var v1 = f(t1);
            if (v1 > 0) up = true; else down = true;
            if ((v0 > 0) != (v1 > 0))
            {
                var at = Refine(f, t0, t1, v0);
                if (v1 > 0) rise ??= at; else set ??= at;
            }
            (t0, v0) = (t1, v1);
        }
        return new(rise, set, up && !down, down && !up);
    }

    private static DateTimeOffset Refine(Func<DateTimeOffset, double> f, DateTimeOffset a, DateTimeOffset b, double va)
    {
        for (var i = 0; i < 12; i++)
        {
            var mid = a + (b - a) / 2;
            var vm = f(mid);
            if ((vm > 0) == (va > 0)) (a, va) = (mid, vm); else b = mid;
        }
        return a + (b - a) / 2;
    }
}
