# TideWatch

![Blazor WebAssembly](https://img.shields.io/badge/Blazor-WebAssembly-lightgrey)
![.NET 10](https://img.shields.io/badge/.NET-10-lightgrey)
![Installable web app](https://img.shields.io/badge/PWA-installable-lightgrey)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)
[![GitHub stars](https://img.shields.io/github/stars/kreaton/TideWatch?style=flat&logo=github&color=yellow)](https://github.com/kreaton/TideWatch/stargazers)

⭐ If TideWatch helps you plan your time on the water, [star it on GitHub](https://github.com/kreaton/TideWatch). It's free, made by one developer, and stars are how other people find it. I'd also be grateful if you [buy me a coffee ☕](https://www.buymeacoffee.com/phejndorf) to show your appreciation.

![TideWatch: tide now, next high and low water, the weather and the day's water level for Esbjerg](images/banner.png)

**Tide tables, a water level forecast with wind and pressure, the weather, and the sun and moon for where you are.**

▶️ **Try it:** <https://kreaton.github.io/TideWatch/>

It is a Blazor WebAssembly app (.NET 10) that runs entirely in the browser, with no server, backend or API keys. It asks for your position, picks the best tide source for it and fetches the data straight from the public services. Your settings and the last result are saved in the browser, so it still shows something offline.

## What's in it

**Tides**
- The water level now, rising or falling, and the next high and low water.
- A chart of the day's water level: the tide prediction and, around Denmark, DMI's forecast with wind and air pressure.
- The day's tide table and the week ahead. Heights in cm from mean sea level, or from LAT (chart datum) at DMI stations.
- Pick the nearest tide stations or search all DMI stations, or use the ocean model at your position.

**Weather**
- Now and every three hours: sky, temperature, wind and gusts (m/s or knots) with direction, rain and its chance.
- Hover over a wind speed to see its Beaufort force, e.g. "Beaufort 4, moderate breeze".

**Sun and moon**
- Sunrise, sunset, moonrise and moonset, also where the sun or moon stays up or down all day.
- The moon phase, how much of it is lit and the days to the next main phase.
- The height above the horizon and the compass direction of the sun and the moon for every hour of the day.

## Where the data comes from

| What | Source | Used when |
|---|---|---|
| Tide predictions | DMI `oceanObs/tidewater` | a DMI station is within 60 km |
| Water level forecast (wind and pressure) | DMI DKSS model (`forecastedr`) | with DMI tides, where the model has sea |
| Tide predictions, Norway | Kartverket tide API | no DMI station nearby |
| Sea level elsewhere (Germany, Sweden, Netherlands ...) | Open-Meteo Marine model | fallback |
| Weather | Open-Meteo (DMI HARMONIE model around Denmark) | always |
| Sun and moon | calculated on the device | always |

All the data is CC BY 4.0 and the footer credits it.

## Caveats

- **Not for navigation.** Use official tide tables and charts.
- The ocean model (outside Denmark and Norway) is coarse near coasts and in harbours.
- Where the tide is small, as in much of Denmark's inner waters, wind and pressure move the water far more than the tide does; the app says so and points to the forecast line.
- Sun and moon times use low-precision formulas: about a minute for the sun and a few minutes for the moon.
- **Open-Meteo's free service is for non-commercial use only**; a commercial version of the app would need their paid plan.
- Location and offline support need HTTPS on a phone (GitHub Pages has it; localhost is the exception).

## Project layout

```
TideWatch.slnx
src/TideWatch/
  Pages/Home.razor   The page: location, station choice, settings, loading and caching
  Components/        Now card, day view (chart, tide table, weather), sun and moon, week table, wind
  Layout/            Main layout with the footer
  BuildInfo.cs       Version, build time and commit shown in the footer
  wwwroot/
    index.html       Host page, <base href>
    css/app.css      All styling
    js/device.js     Geolocation and localStorage
    manifest.webmanifest, service-worker*.js
    icons/           App icons and favicon, rendered from art/icon.svg
src/TideWatch.Core/  Data clients (DMI, Kartverket, Open-Meteo), source selection, tide maths,
                     sun and moon (Astro.cs), the SVG chart (plain C#, no Blazor)
tests/TideWatch.Tests/
  Program.cs         Checks the core code against a fake network, without a browser
art/icon.svg         Source of the app icon
tools/
  make-icons.ps1     Renders the PNG icons from art/icon.svg
  make-banner.ps1    Takes the README banner (images/banner.png) from the running app
```

## Running locally

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet run --project src/TideWatch
```

Then open http://localhost:5262 and allow location access.

Stop the app before building it again. A running dev server keeps the list of files it started with, and after a rebuild the page can hang while loading.

## Tests

```bash
dotnet run --project tests/TideWatch.Tests
```

The test runner checks distances and compass points, finding high and low water in a curve, days across daylight saving time, the DMI, Kartverket and Open-Meteo parsers on real responses, the choice of tide source and the fallbacks when a service is down (against a fake network), chart datum and knots, the Beaufort scale, sun and moon times and phases, the chart and the offline cache. The exit code is the number of failed checks.

## Publishing

Pushing to `main` runs the tests, builds the app and deploys it to GitHub Pages (<https://kreaton.github.io/TideWatch/>) with [`.github/workflows/deploy.yml`](.github/workflows/deploy.yml). The version is `1.0.<run number>`, set in [`Directory.Build.props`](Directory.Build.props).

Pages serves the app from `/TideWatch/`, so the workflow rewrites `<base href="/" />` in `index.html` to match.

## Icons and banner

Both are made with Windows PowerShell and headless Edge:

```bash
powershell -File tools/make-icons.ps1
powershell -File tools/make-banner.ps1   # with the app running on localhost:5262
```

## Changelog

See [CHANGELOG.md](https://github.com/kreaton/TideWatch/blob/changelog/CHANGELOG.md) for what changed in each deployed version. It is rebuilt from the commit history after every deploy (`.github/workflows/changelog.yml`).

## License & Authorship

This project is distributed under the terms of the [MIT License](LICENSE).

**AI authorship note:** Most of the source code in this repository was generated with AI coding agents (Claude Code), under my direction and review. Purely AI-generated material may not be eligible for copyright protection in some jurisdictions. To the extent any part of this project is protected by copyright, it is licensed under the MIT License, and the license's warranty and liability disclaimers apply to the project as a whole.

<!-- notices:start -->
### Independent development

TideWatch is an independent, personal project developed by Per Hejndorf. It is not affiliated with, endorsed by or sponsored by DMI (the Danish Meteorological Institute), Kartverket (the Norwegian Mapping Authority), Open-Meteo, Microsoft or any other rights holder. Product names and logos are trademarks of their respective owners and are used only to identify the services and tools the project works with.

### Third-party notices and asset provenance

[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) lists every third-party library, font and online service the project uses, with version, licence, source and whether it was modified. It also records where the icons, images, audio and video came from and how they are licensed.
<!-- notices:end -->
