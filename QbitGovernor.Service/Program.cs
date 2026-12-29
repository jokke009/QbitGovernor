using QbitGovernor.Service;
using QbitGovernor.Service.Events;
using QbitGovernor.Service.Hubs;
using QbitGovernor.Service.Settings;
using QbitGovernor.Shared.Hubs;

// Published applications can be launched from any working directory.
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = Directory.Exists(Path.Combine(AppContext.BaseDirectory, "wwwroot"))
        ? AppContext.BaseDirectory : null
});

if (string.IsNullOrWhiteSpace(builder.Configuration["urls"]))
    builder.WebHost.UseUrls("http://localhost:5000");

builder.Services.Configure<AppSettings>(builder.Configuration.GetSection("Config"));

builder.Services.AddSingleton<ISettingsStore, SettingsStore>();
builder.Services.AddSingleton<IGovernorEvents, GovernorEvents>();

builder.Services.AddSingleton<Worker>();
builder.Services.AddHostedService(provider => provider.GetRequiredService<Worker>());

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

public partial class Program { }
