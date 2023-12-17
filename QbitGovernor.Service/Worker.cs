using Microsoft.Extensions.Options;
using QbitApi.Library;
using System.Text.Json;

namespace QbitGovernor.Service
{
    public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private IHttpClientFactory _httpClientFactory;
        private readonly AppSettings _options;

        public Worker(IHttpClientFactory httpClientFactory, IOptions<AppSettings> options)
        {
            _options = options.Value;
            _httpClientFactory = httpClientFactory;
            //_logger.LogInformation("Config loaded: " + _options.Title);

        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                if (_logger.IsEnabled(LogLevel.Information))
                {
                    _logger.LogInformation("Worker running at: {time}", DateTimeOffset.Now);
                }
                await Task.Delay(2000, stoppingToken);
            }
        }

        private async Task<GlobalTransferInfo> GetGlobalTransferInfo()
        {
            try
            {
                var client = _httpClientFactory.CreateClient();
                var apiUrl = "test";
                var response = await client.GetAsync(apiUrl);

               //var result = JsonSerializer.Deserialize<GlobalTransferInfo>(response);
                return null;
            }
            catch (Exception ex)
            {
                return null;
            }
        }

    }
}
