using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using TideWatch;
using TideWatch.Core;
using TideWatch.Core.Sources;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(_ => new HttpClient { Timeout = TimeSpan.FromSeconds(25) });
builder.Services.AddScoped<DmiClient>();
builder.Services.AddScoped<KartverketClient>();
builder.Services.AddScoped<OpenMeteoClient>();
builder.Services.AddScoped<TideService>();

await builder.Build().RunAsync();
