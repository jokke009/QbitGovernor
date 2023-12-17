using QbitGovernor.Service;


HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
IHostEnvironment env = builder.Environment;

builder.Configuration
    .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
    .AddJsonFile($"appsettings.{env.EnvironmentName}.json", true, true);


builder.Services
    .AddHttpClient()
    .AddHostedService<Worker>()
    .Configure<AppSettings>(builder.Configuration.GetSection("Config"));



var host = builder.Build();
host.Run();
