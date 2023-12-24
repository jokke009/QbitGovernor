using Microsoft.Extensions.Options;
using QbitApi.Library;
using QbitApi.Library.Queries;
using System.Collections.Concurrent;
using System.Text.Json;

namespace QbitGovernor.Service
{
    public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private QbitService _qbService;
        private readonly AppSettings _options;

        private ConcurrentDictionary<string, TorrentInfo> _hashToObjectMap = new ConcurrentDictionary<string, TorrentInfo>();


        public Worker(ILogger<Worker> logger ,QbitService qbService, IOptions<AppSettings> options)
        {
            _logger = logger;
            _options = options.Value;
            _qbService = qbService;
            //_logger.LogInformation("Config loaded: " + _options.Title);

        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var test2 = _qbService.Logout();
            _logger.LogInformation("Logout: " + test2.Result);
            await Task.Delay(2000, stoppingToken);
            var test = _qbService.Login("admin","adminadmin");
            _logger.LogInformation("Login: " + test.Result);
            await Task.Delay(2000, stoppingToken);
            var test5 = await _qbService.GetTorrentList();
            _hashToObjectMap.Clear();
            _hashToObjectMap = new ConcurrentDictionary<string, TorrentInfo>(test5.ToDictionary(tor => tor.Hash, tor=>tor));
            _logger.LogInformation("torrents count: " + test5.Count);

            await Task.Delay(2000, stoppingToken);
            while (!stoppingToken.IsCancellationRequested)
            {
                //var response = _qbService.GetGlobalTransferInfo();
                if (_logger.IsEnabled(LogLevel.Information))
                {
                    var test3 = _qbService.GetGlobalTransferInfo();
                    _logger.LogInformation("Worker running at: {time}", DateTimeOffset.Now);
                    _logger.LogInformation("global info: " + test3.Result.DownloadInfoSpeed);


                }
                await Task.Delay(2000, stoppingToken);
            }
        }

        private void ProcessTorrent()
        {
            if(_hashToObjectMap.Count > 0)
            {
                foreach (var torrent in _hashToObjectMap)
                {
                    var query = new TorrentContentsQuery();
                    var result = _qbService.GetTorrentContents(query); 
                }
            }
        }


    }
}
