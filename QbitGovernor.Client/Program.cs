using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using QbitGovernor.Client;
using QbitGovernor.Client.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Singleton: SignalR connection lives for the lifetime of the WASM app.
builder.Services.AddSingleton<GovernorHubClient>();

await builder.Build().RunAsync();
