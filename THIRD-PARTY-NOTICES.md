# Third-party notices

**TideWatch** is © 2026 Per Hejndorf and is licensed under the [MIT License](LICENSE), except where stated below. This file lists the third-party components, data services and assets it uses, each under its own licence. Licence texts and copyright notices are kept by the upstream projects at the *Source* links; where a licence requires its notice to travel with binaries, the upstream package already carries it.

_Last reviewed: 2026-12-21. Versions are the ones resolved in this repository at that date; Dependabot keeps them current, so check the project files for the exact version of a given release._

## Libraries included in the application

| Library | Version | Licence | Source | Modified |
|---|---|---|---|---|
| .NET runtime and Blazor WebAssembly (shipped in `_framework/`) | 10.0 | MIT | [dotnet/runtime](https://github.com/dotnet/runtime), [dotnet/aspnetcore](https://github.com/dotnet/aspnetcore) | No |
| Microsoft.AspNetCore.Components.WebAssembly | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.AspNetCore.Components.WebAssembly/10.0.16) | No |
| Blazor service worker (`wwwroot/service-worker*.js`) | from the .NET 10 Blazor PWA template | MIT | [dotnet/aspnetcore](https://github.com/dotnet/aspnetcore) | Yes: serves from a subfolder, skips the integrity check for the rewritten `index.html` |

<details>
<summary>Indirect (transitive) dependencies — 25 packages</summary>

These packages are pulled in by the libraries above and are shipped with the application. All are used unmodified.

| Library | Version | Licence | Source | Modified |
|---|---|---|---|---|
| Microsoft.AspNetCore.Authorization | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.AspNetCore.Authorization/10.0.16) | No |
| Microsoft.AspNetCore.Components | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.AspNetCore.Components/10.0.16) | No |
| Microsoft.AspNetCore.Components.Forms | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.AspNetCore.Components.Forms/10.0.16) | No |
| Microsoft.AspNetCore.Components.Web | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.AspNetCore.Components.Web/10.0.16) | No |
| Microsoft.AspNetCore.Metadata | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.AspNetCore.Metadata/10.0.16) | No |
| Microsoft.Extensions.Configuration | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.Configuration/10.0.16) | No |
| Microsoft.Extensions.Configuration.Abstractions | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.Configuration.Abstractions/10.0.16) | No |
| Microsoft.Extensions.Configuration.Binder | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.Configuration.Binder/10.0.16) | No |
| Microsoft.Extensions.Configuration.FileExtensions | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.Configuration.FileExtensions/10.0.16) | No |
| Microsoft.Extensions.Configuration.Json | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.Configuration.Json/10.0.16) | No |
| Microsoft.Extensions.DependencyInjection | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.DependencyInjection/10.0.16) | No |
| Microsoft.Extensions.DependencyInjection.Abstractions | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.DependencyInjection.Abstractions/10.0.16) | No |
| Microsoft.Extensions.Diagnostics | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.Diagnostics/10.0.16) | No |
| Microsoft.Extensions.Diagnostics.Abstractions | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.Diagnostics.Abstractions/10.0.16) | No |
| Microsoft.Extensions.FileProviders.Abstractions | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.FileProviders.Abstractions/10.0.16) | No |
| Microsoft.Extensions.FileProviders.Physical | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.FileProviders.Physical/10.0.16) | No |
| Microsoft.Extensions.FileSystemGlobbing | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.FileSystemGlobbing/10.0.16) | No |
| Microsoft.Extensions.Logging | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.Logging/10.0.16) | No |
| Microsoft.Extensions.Logging.Abstractions | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.Logging.Abstractions/10.0.16) | No |
| Microsoft.Extensions.Options | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.Options/10.0.16) | No |
| Microsoft.Extensions.Options.ConfigurationExtensions | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.Options.ConfigurationExtensions/10.0.16) | No |
| Microsoft.Extensions.Primitives | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.Primitives/10.0.16) | No |
| Microsoft.Extensions.Validation | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.Validation/10.0.16) | No |
| Microsoft.JSInterop | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.JSInterop/10.0.16) | No |
| Microsoft.JSInterop.WebAssembly | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.JSInterop.WebAssembly/10.0.16) | No |

</details>

`TideWatch.Core` (in this repository) has no package dependencies.

## Build, test and tooling (not distributed)

Used to build, test or render promotional material only; not part of the shipped application.

| Library | Version | Licence | Source | Modified |
|---|---|---|---|---|
| Microsoft.AspNetCore.Components.WebAssembly.DevServer | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.AspNetCore.Components.WebAssembly.DevServer/10.0.16) | No |

## Online services and data

The app calls these public services directly from the browser. No data is copied into the repository, and no API keys are used.

| Service | Used for | Terms |
|---|---|---|
| [DMI Open Data](https://www.dmi.dk/friedata) (`opendataapi.dmi.dk`: `oceanObs` tide predictions and stations, `forecastedr` DKSS storm surge model) | Tide predictions and water level forecast around Denmark, the Faroes and Greenland | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/), © DMI; credited in the app's footer |
| [Kartverket tide API](https://vannstand.kartverket.no/tideapi_en.html) (`vannstand.kartverket.no`) | Tide predictions in Norway | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/), © Kartverket; credited in the app's footer |
| [Open-Meteo](https://open-meteo.com) Forecast API (`api.open-meteo.com`) and Marine API (`marine-api.open-meteo.com`) | Weather forecast, and sea level from the ocean model outside Denmark and Norway | Data [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/); the free API is for non-commercial use only ([terms](https://open-meteo.com/en/terms)); credited in the app's footer |

Sun and moon positions, rise and set times and phases are calculated in the app (`src/TideWatch.Core/Astro.cs`) from published low-precision formulas (the Astronomical Almanac and Jean Meeus, *Astronomical Algorithms*, as also used by the suncalc library). No code was copied from those sources.

## Icons, images, audio and video

| Asset(s) | Origin | Licence |
|---|---|---|
| `art/icon.svg`, `src/TideWatch/wwwroot/icons/` (8 files: .png, rendered from `art/icon.svg` by `tools/make-icons.ps1`) | Drawn by the author as plain SVG shapes (written with an AI coding agent), not made with an image-generation tool | MIT (as part of this project) |
| `images/banner.png` | Screenshot of the app, taken by `tools/make-banner.ps1` | MIT (as part of this project) |
| The water level chart | Drawn as SVG at run time by the app's own code (`src/TideWatch.Core/ChartSvg.cs`) | MIT (as part of this project) |
| `src/TideWatch/wwwroot/bmc-logo.svg` | The Buy Me a Coffee cup logo, the same file the author's other apps use, shown only next to the link to the author's Buy Me a Coffee page | Logo and trademark of Buy Me a Coffee; not covered by this project's licence |
| Emoji in the interface (☀️ 🌙 🌕 📍 and the weather symbols) | Not shipped: drawn at run time by the fonts installed on the user's device | — |

No fonts, audio or video files are shipped.

## Trademarks

DMI, Kartverket and Open-Meteo are named only to identify the data sources the app uses. Buy Me a Coffee is a trademark of its owner. Microsoft, Windows, .NET, Blazor and other Microsoft product names are trademarks of the Microsoft group of companies. All other product names, logos and brands mentioned in this repository are the property of their respective owners. They are used only to identify the services and tools this project works with, and their use does not imply endorsement.
