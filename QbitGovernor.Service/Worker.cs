using Microsoft.Extensions.Options;
using QbitApi.Library;
using QbitApi.Library.Queries;
using QbitGovernor.Service.Models;
using System.Collections.Concurrent;
using System.Collections.Generic;
using File = QbitGovernor.Service.Models.File;

namespace QbitGovernor.Service
{
    public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private QbitService _qbService;
        private readonly AppSettings _options;

        private ConcurrentDictionary<string, TorrentInfo> _hashToObjectMap = new ConcurrentDictionary<string, TorrentInfo>();

        //working buffer, model that holds all REST received data
        private ConcurrentDictionary<string, Torrent>? _torrents = null;

        private bool _isAuthenticated = false;

        public bool IsAuthenticated { get => _isAuthenticated; set => _isAuthenticated = value; }

        public Worker(ILogger<Worker> logger, QbitService qbService, IOptions<AppSettings> options)
        {
            _logger = logger;
            _options = options.Value;
            _qbService = qbService;
            
            //_logger.LogInformation("Config loaded: " + _options.Title);

        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await Init(stoppingToken);

            await Task.Delay(2000, stoppingToken);

            await ProcessTorrent();

           // ProcessTorrent();
            while (!stoppingToken.IsCancellationRequested)
            {
                if (!IsAuthenticated) return;
                //var response = _qbService.GetGlobalTransferInfo();
                if (_logger.IsEnabled(LogLevel.Information))
                {
                    var test3 = _qbService.GetGlobalTransferInfo();
                    _logger.LogInformation("Worker running at: {time}, global speed: {speed}B/s", DateTimeOffset.Now, test3.Result.DownloadInfoSpeed);


                }
                await Task.Delay(2000, stoppingToken);
            }
        }

        private async Task Init(CancellationToken stoppingToken)
        {
          //  _torrents = new ConcurrentDictionary<string, Torrent>();

            var test2 = _qbService.Logout();
            _logger.LogInformation("Logout: " + test2.Result);
            await Task.Delay(2000, stoppingToken);
            var test = await _qbService.Login(_options.Username, _options.Password);

            if (!test) return;

            IsAuthenticated = true;
            _logger.LogInformation("Login Success!");
            await Task.Delay(2000, stoppingToken);
            var torlist = await _qbService.GetTorrentList();

            if (torlist == null) return;
                
            _torrents = new ConcurrentDictionary<string, Torrent>(torlist.ToDictionary(tor => tor.Hash, tor=> new Torrent(tor.Hash)));

            //populate torrents with their files

            foreach(var torrent in _torrents) 
            {
                var query = new TorrentContentsQuery { Hash = torrent.Key };
                var result = await _qbService.GetTorrentContents(query);

                //add the files to that torrent

                foreach(TorrentFile torfile in result) 
                {
                    torrent.Value.Files.TryAdd(torfile.Index, new File(torfile.Index, torfile.Name, torfile.Size, (torfile.Priority==TorrentFile.FilePriority.DoNotDownload)));
                }
                
            }



        }

        private async Task ProcessTorrent()
        {
            if (_torrents?.Count > 0)
            {
                foreach (var torrent in _torrents)
                {
                    foreach(var file in  torrent.Value.Files)
                    {
                        if (_options.extFilters.Any(s => file.Value.Name.Contains(s)))
                        {
                            file.Value.Skip = true;
                        }
                    }


                    if (torrent.Value.GetSkipFileIds().Count > 0)
                    {
                        _qbService.SetMultipleFilePriorities(torrent.Key, torrent.Value.GetSkipFileIds(), (int)TorrentFile.FilePriority.DoNotDownload);
                    }
                
                }
            }
        }

        // removes torrents that have been completed
        private async Task ProcessAutoCleanup()
        {
            TorrentListQuery seedFilter = new TorrentListQuery
            {
                Filter = TorrentListFilter.Seeding
            };
            var seedingList = await _qbService.GetTorrentList(seedFilter);
        }


    }
}
