using QbitGovernor.Service;


HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
IHostEnvironment env = builder.Environment;

builder.Configuration
    .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
    .AddJsonFile($"appsettings.{env.EnvironmentName}.json", true, true);

builder.Services.AddHttpClient<QbitService>(
    client =>
    {
        // Set the base address of the typed client.
        //client.BaseAddress = new Uri("http://192.168.1.168:8080/");

        // Add a user-agent default request header.
        client.DefaultRequestHeaders.UserAgent.ParseAdd("dotnet-docs");
    })
        .ConfigurePrimaryHttpMessageHandler(() =>
        {
            return new SocketsHttpHandler()
            {
                PooledConnectionLifetime = TimeSpan.FromMinutes(2),
                UseCookies = true
                
            };
        })
    .SetHandlerLifetime(Timeout.InfiniteTimeSpan); // Disable rotation, as it is handled by PooledConnectionLifetime;

builder.Services
    .AddHostedService<Worker>()
    .Configure<AppSettings>(builder.Configuration.GetSection("Config"));



var host = builder.Build();
host.Run();
