using QbitGovernor.Service;
using QbitGovernor.Service.Events;
using QbitGovernor.Service.Hubs;
using QbitGovernor.Service.Settings;
using QbitGovernor.Shared.Hubs;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration
    .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", true, true);

// Local UI only by default; user can override via ASPNETCORE_URLS / launchSettings.
builder.WebHost.UseUrls("http://localhost:5000");

builder.Services.Configure<AppSettings>(builder.Configuration.GetSection("Config"));

builder.Services.AddSingleton<ISettingsStore, SettingsStore>();
builder.Services.AddSingleton<IGovernorEvents, GovernorEvents>();

builder.Services.AddHttpClient<QbitService>(client =>
    {
        client.DefaultRequestHeaders.UserAgent.ParseAdd("QbitGovernor");
    })
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
    {
        PooledConnectionLifetime = TimeSpan.FromMinutes(2),
        UseCookies = true
    })
    .SetHandlerLifetime(Timeout.InfiniteTimeSpan);

builder.Services.AddHostedService<Worker>();

builder.Services.AddSignalR();

// Blazor WASM hosting + the dev-time MapWhen for /_framework etc.
var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
}

app.UseBlazorFrameworkFiles();
app.UseStaticFiles();

app.UseRouting();

app.MapHub<GovernorHub>(HubConstants.HubPath);

app.MapFallbackToFile("index.html");

app.Run();
