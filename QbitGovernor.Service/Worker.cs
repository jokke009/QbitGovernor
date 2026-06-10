using System.Collections.Concurrent;
using QbitApi.Library;
using QbitApi.Library.Queries;
using QbitGovernor.Service.Events;
using QbitGovernor.Service.Models;
using QbitGovernor.Service.Settings;
using QbitGovernor.Shared.Models;
using File = QbitGovernor.Service.Models.File;

namespace QbitGovernor.Service
{
    public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private readonly QbitService _qbService;
        private readonly ISettingsStore _settings;
        private readonly IGovernorEvents _events;

        private ConcurrentDictionary<string, Torrent>? _torrents;
        private bool _isAuthenticated;
        private CancellationTokenSource? _reinitCts;

        public bool IsAuthenticated { get => _isAuthenticated; private set => _isAuthenticated = value; }

        public Worker(
            ILogger<Worker> logger,
            QbitService qbService,
            ISettingsStore settings,
            IGovernorEvents events)
        {
            _logger = logger;
            _qbService = qbService;
            _settings = settings;
            _events = events;

            _settings.Changed += OnSettingsChanged;
        }

        private void OnSettingsChanged(object? sender, SettingsDto e)
        {
            _logger.LogInformation("Settings changed; scheduling worker re-init.");
            IsAuthenticated = false;
            // Cancel any in-flight Task.Delay so the next loop iteration restarts init promptly.
            _reinitCts?.Cancel();
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested && !IsAuthenticated)
            {
                if (await TryInit(stoppingToken)) break;

                _logger.LogWarning("Initialization failed; retrying in 10s.");
                await DelayWithReinitInterrupt(TimeSpan.FromSeconds(10), stoppingToken);
            }

            if (stoppingToken.IsCancellationRequested) return;

            await ProcessTorrent(stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                if (!IsAuthenticated)
                {
                    if (!await TryInit(stoppingToken))
                    {
                        await DelayWithReinitInterrupt(TimeSpan.FromSeconds(10), stoppingToken);
                        continue;
                    }
                    await ProcessTorrent(stoppingToken);
                }

                if (_logger.IsEnabled(LogLevel.Information))
                {
                    var info = await _qbService.GetGlobalTransferInfo();
                    if (info != null)
                    {
                        _logger.LogInformation(
                            "Worker running at: {time}, global speed: {speed}B/s",
                            DateTimeOffset.Now,
                            info.DownloadInfoSpeed);
                    }
                    else
                    {
                        _logger.LogWarning("GetGlobalTransferInfo returned null; session may have expired.");
                        await _events.RecordAsync(
                            GovernorLogLevel.Warning,
                            "Session",
                            "Lost connection to qBittorrent; will re-authenticate.",
                            stoppingToken);
                        IsAuthenticated = false;
                    }
                }

                await DelayWithReinitInterrupt(TimeSpan.FromSeconds(2), stoppingToken);
            }
        }

        /// <summary>
        /// Awaits a delay that can be cut short by a settings change so re-init
        /// happens promptly rather than after the next scheduled tick.
        /// </summary>
        private async Task DelayWithReinitInterrupt(TimeSpan delay, CancellationToken stoppingToken)
        {
            using var local = new CancellationTokenSource();
            _reinitCts = local;
            try
            {
                using var linked = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken, local.Token);
                await Task.Delay(delay, linked.Token);
            }
            catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
            {
                // Reinit was requested; swallow.
            }
            finally
            {
                _reinitCts = null;
            }
        }

        private async Task<bool> TryInit(CancellationToken stoppingToken)
        {
            try
            {
                var current = _settings.Current;

                var logoutResult = await _qbService.Logout();
                _logger.LogInformation("Logout: {Result}", logoutResult);
                await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);

                var loggedIn = await _qbService.Login(current.Username, current.Password);
                if (!loggedIn)
                {
                    _logger.LogError("Login failed for user {User} at {Endpoint}.",
                        current.Username, current.ServerBaseEndPoint);
                    await _events.RecordAsync(
                        GovernorLogLevel.Error,
                        "Login",
                        $"Login attempt failed for user '{current.Username}' at {current.ServerBaseEndPoint}.",
                        stoppingToken);
                    return false;
                }

                IsAuthenticated = true;
                _logger.LogInformation("Login Success!");
                await _events.RecordAsync(
                    GovernorLogLevel.Information,
                    "Login",
                    $"Login successful as '{current.Username}' at {current.ServerBaseEndPoint}.",
                    stoppingToken);
                await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);

                var torlist = await _qbService.GetTorrentList();
                if (torlist == null)
                {
                    _logger.LogError("GetTorrentList returned null after successful login.");
                    await _events.RecordAsync(
                        GovernorLogLevel.Error,
                        "Init",
                        "GetTorrentList returned null after a successful login.",
                        stoppingToken);
                    IsAuthenticated = false;
                    return false;
                }

                _torrents = new ConcurrentDictionary<string, Torrent>(
                    torlist
                        .Where(tor => tor != null && !string.IsNullOrEmpty(tor!.Hash))
                        .ToDictionary(tor => tor!.Hash, tor => new Torrent(tor!.Hash)));

                foreach (var torrent in _torrents)
                {
                    var query = new TorrentContentsQuery { Hash = torrent.Key };
                    var result = await _qbService.GetTorrentContents(query);
                    if (result == null) continue;

                    foreach (TorrentFile? torfile in result)
                    {
                        if (torfile == null) continue;
                        torrent.Value.Files.TryAdd(
                            torfile.Index,
                            new File(
                                torfile.Index,
                                torfile.Name,
                                torfile.Size,
                                torfile.Priority == TorrentFile.FilePriority.DoNotDownload));
                    }
                }

                await _events.RecordAsync(
                    GovernorLogLevel.Information,
                    "Init",
                    $"Loaded {_torrents.Count} torrent(s).",
                    stoppingToken);

                return true;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during initialization.");
                await _events.RecordAsync(
                    GovernorLogLevel.Error,
                    "Init",
                    $"Unexpected error during initialization: {ex.Message}",
                    stoppingToken);
                IsAuthenticated = false;
                return false;
            }
        }

        private async Task ProcessTorrent(CancellationToken stoppingToken)
        {
            if (_torrents == null || _torrents.IsEmpty) return;

            var extFilters = _settings.Current.ExtFilters;
            var updated = 0;

            foreach (var torrent in _torrents)
            {
                foreach (var file in torrent.Value.Files)
                {
                    if (extFilters.Any(s => file.Value.Name.Contains(s)))
                    {
                        file.Value.Skip = true;
                    }
                }

                var skipIds = torrent.Value.GetSkipFileIds();
                if (skipIds.Count == 0) continue;

                var result = await _qbService.SetMultipleFilePriorities(
                    torrent.Key,
                    skipIds,
                    (int)TorrentFile.FilePriority.DoNotDownload);

                if (!string.Equals(result, "success", StringComparison.Ordinal))
                {
                    _logger.LogWarning(
                        "Failed to update file priorities for torrent {Hash} ({FileCount} files): {Result}",
                        torrent.Key, skipIds.Count, result);
                }
                else
                {
                    updated++;
                }
            }

            await _events.RecordAsync(
                GovernorLogLevel.Information,
                "ProcessTorrent",
                $"ProcessTorrent applied skip rules to {updated} torrent(s).",
                stoppingToken);
        }

        // removes torrents that have been completed
        private async Task ProcessAutoCleanup(CancellationToken stoppingToken)
        {
            var seedFilter = new TorrentListQuery
            {
                Filter = TorrentListFilter.Seeding
            };
            var seedingList = await _qbService.GetTorrentList(seedFilter);

            await _events.RecordAsync(
                GovernorLogLevel.Information,
                "ProcessAutoCleanup",
                $"ProcessAutoCleanup executed; found {seedingList?.Count ?? 0} seeding torrent(s).",
                stoppingToken);
        }

        public override void Dispose()
        {
            _settings.Changed -= OnSettingsChanged;
            _reinitCts?.Dispose();
            base.Dispose();
        }
    }
}
