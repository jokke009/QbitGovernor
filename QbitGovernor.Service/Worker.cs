using System.Collections.Concurrent;
using QbitApi.Library;
using QbitApi.Library.Queries;
using QbitGovernor.Service.Events;
using QbitGovernor.Service.Settings;
using QbitGovernor.Shared.Models;

namespace QbitGovernor.Service;

public sealed class Worker(ISettingsStore settings, IGovernorEvents events,
    ILogger<Worker> logger) : BackgroundService
{
    private readonly ConcurrentDictionary<SettingsDto, InstanceStatus> _status = new();

    private sealed class Session(QbitService api, CancellationToken lifetime)
    {
        public QbitService Api { get; } = api;
        public CancellationToken Lifetime { get; } = lifetime;
        public SemaphoreSlim Gate { get; } = new(1, 1);
    }

    private readonly ConcurrentDictionary<SettingsDto, Session> _sessions = new();
    private readonly SemaphoreSlim _control = new(1, 1);
    private volatile bool _monitoring = true;
    private GovernorSettings? _snapshot;
    private CancellationTokenSource? _lifetime;
    private Task _workers = Task.CompletedTask;

    public GovernorStatus GetStatus()
    {
        var running = _monitoring;
        var rows = settings.Current.Instances.Select(instance =>
        {
            if (running && _status.TryGetValue(instance, out var status)) return status;

            var state = !instance.Enabled ? ConnectionState.Disabled :
                running ? ConnectionState.Checking : ConnectionState.Stopped;
            return new InstanceStatus(instance.Id, instance.Title, instance.ServerBaseEndPoint, state, null, null);
        }).ToList();
        return new(running, rows);
    }

    private void Report(SettingsDto instance, ConnectionState state, string detail)
    {
        _status[instance] = new(instance.Id, instance.Title, instance.ServerBaseEndPoint,
            state, DateTimeOffset.UtcNow, detail);
    }

    public async Task<ConnectionTestResult> TestConnectionAsync(ConnectionTestRequest request, CancellationToken token)
    {
        var target = new SettingsDto { ServerBaseEndPoint = request.Endpoint };
        if (!target.ValidEndpoint())
            return new(false, "Enter a valid qBittorrent address and port.");

        var saved = settings.Current.Instances.Find(item =>
            item.Id == request.Id && item.ServerBaseEndPoint == request.Endpoint);
        var password = request.Password;
        string? apiKey = null;
        if (request.UseApiKey)
        {
            apiKey = string.IsNullOrWhiteSpace(request.ApiKey) ? saved?.ApiKey : request.ApiKey.Trim();
            if (!SettingsDto.ValidApiKey(apiKey))
                return new(false, "Enter a valid qBittorrent API key.");
        }
        else
        {
            if (string.IsNullOrEmpty(password) && saved?.Username == request.Username)
                password = saved?.Password;
            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrEmpty(password))
                return new(false, "Enter a username and password for this connection.");
        }

        // A separate client keeps the test independent of the monitoring session.
        using var api = new QbitService(request.Endpoint, logger, apiKey);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));
        try
        {
            if (!request.UseApiKey)
            {
                var login = await api.Login(request.Username, password!, timeout.Token);
                if (!login.Success) return login;
            }
            try
            {
                var torrents = await api.GetTorrentList(token: timeout.Token);
                timeout.Token.ThrowIfCancellationRequested();
                return torrents == null
                    ? new(false, "Could not read the torrent list. Check the Web UI address and credentials.")
                    : new(true, $"Connected to {request.Endpoint}. Read {torrents.Count} torrent(s).");
            }
            finally
            {
                if (!request.UseApiKey) await api.Logout(timeout.Token);
            }
        }
        catch (UnauthorizedAccessException ex)
        {
            return new(false, ex.Message);
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            return new(false, "Connection test timed out.");
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await _control.WaitAsync(stoppingToken);
                try
                {
                    if (_monitoring && _snapshot != settings.Current)
                        await RestartWorkersAsync();
                }
                finally
                {
                    _control.Release();
                }
                await Task.Delay(1000, stoppingToken);
            }
        }
        finally
        {
            await _control.WaitAsync();
            try
            {
                _monitoring = false;
                await RestartWorkersAsync();
            }
            finally
            {
                _control.Release();
            }
        }
    }

    public async Task<GovernorStatus> SetMonitoringAsync(bool enabled, CancellationToken token)
    {
        await _control.WaitAsync(token);
        try
        {
            if (_monitoring != enabled)
            {
                _monitoring = enabled;
                await RestartWorkersAsync();
                await events.RecordAsync(GovernorLogLevel.Information, "Service",
                    enabled ? "Monitoring resumed." : "Monitoring stopped.");
            }
            return GetStatus();
        }
        finally
        {
            _control.Release();
        }
    }

    // Only called while holding _control. Wait for old requests to finish before starting new ones.
    private async Task RestartWorkersAsync()
    {
        if (_lifetime != null)
        {
            await _lifetime.CancelAsync();
            try
            {
                await _workers;
            }
            catch (OperationCanceledException) when (_lifetime.IsCancellationRequested) { }
            _lifetime.Dispose();
            _lifetime = null;
        }
        _status.Clear();
        if (!_monitoring) return;

        _snapshot = settings.Current;
        _lifetime = new CancellationTokenSource();
        _workers = Task.WhenAll(_snapshot.Instances.Where(item => item.Enabled)
            .Select(item => MonitorAsync(item, _lifetime.Token)));
    }

    public async Task<TorrentActionResult> RunTorrentActionAsync(
        Guid instanceId, string endpoint, TorrentAction action, CancellationToken token)
    {
        var current = settings.Current.Instances.Find(item =>
            item.Id == instanceId && item.ServerBaseEndPoint == endpoint);
        if (current == null || !_sessions.TryGetValue(current, out var session))
            return new(false, "This instance is no longer connected. Refresh Status.");

        using var linked = CancellationTokenSource.CreateLinkedTokenSource(token, session.Lifetime);
        var cancellation = linked.Token;
        await session.Gate.WaitAsync(cancellation);

        var label = $"{current.Title} ({endpoint})";
        try
        {
            cancellation.ThrowIfCancellationRequested();
            if (!_monitoring || !settings.Current.Instances.Contains(current) ||
                !_status.TryGetValue(current, out var status) || status.State != ConnectionState.Connected)
                return new(false, "This instance is no longer connected. Refresh Status.");

            var result = action switch
            {
                TorrentAction.SkipFiles => await SkipOnceAsync(session.Api, current, label, cancellation),
                TorrentAction.RemoveCompleted => await RemoveCompletedAsync(session.Api, current, cancellation),
                _ => new TorrentActionResult(false, "Unknown torrent action.")
            };
            await events.RecordAsync(result.Success ? GovernorLogLevel.Information : GovernorLogLevel.Warning,
                label, result.Message, cancellation);
            return result;
        }
        catch (Exception ex) when (!cancellation.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Manual action failed for {Instance}", label);
            const string message = "Could not finish the action. Check the connection and logs.";
            await events.RecordAsync(GovernorLogLevel.Warning, label, message, cancellation);
            return new(false, message);
        }
        finally
        {
            session.Gate.Release();
        }
    }

    private static IEnumerable<string> CompletedHashes(IEnumerable<TorrentInfo?> torrents) =>
        torrents.OfType<TorrentInfo>()
            .Where(item => item.Progress == 1 && item.AmountLeft == 0 &&
                !string.IsNullOrWhiteSpace(item.Hash) && !item.Hash.Contains('|') &&
                !item.Hash.Equals("all", StringComparison.OrdinalIgnoreCase))
            .Select(item => item.Hash).Distinct(StringComparer.OrdinalIgnoreCase);

    private async Task<TorrentActionResult> RemoveCompletedAsync(
        QbitService api, SettingsDto current, CancellationToken token)
    {
        var query = new TorrentListQuery { Filter = TorrentListFilter.Completed };
        var torrents = await api.GetTorrentList(query, token);
        if (torrents == null) return new(false, "Could not load completed torrents.");

        var hashes = CompletedHashes(torrents).ToList();
        if (hashes.Count == 0) return new(true, "No completed torrents found.");
        if (!settings.Current.Instances.Contains(current))
            return new(false, "Settings changed. Run the action again.");

        token.ThrowIfCancellationRequested();
        var result = await api.DeleteTorrents(hashes, deleteFiles: false, token: token);
        return result == "success"
            ? new(true, $"Removed {hashes.Count} completed torrent(s). Files kept on disk.")
            : new(false, "Could not remove completed torrents. Check qBittorrent.");
    }

    private async Task<TorrentActionResult> SkipOnceAsync(
        QbitService api, SettingsDto current, string label, CancellationToken token)
    {
        var torrents = await api.GetTorrentList(token: token);
        if (torrents == null) return new(false, "Could not load torrents.");

        var count = await SkipFilesAsync(api, current, torrents, null, label, token);
        return new(true, count == 0 ? "No additional files to skip." : $"Skipped {count} file(s).");
    }

    private async Task MonitorAsync(SettingsDto current, CancellationToken stoppingToken)
    {
        if (current.UseApiKey && !SettingsDto.ValidApiKey(current.ApiKey))
        {
            Report(current, ConnectionState.Retrying, "Enter a valid qBittorrent API key.");
            return;
        }
        using var api = new QbitService(current.ServerBaseEndPoint, logger,
            current.UseApiKey ? current.ApiKey : null);
        var session = new Session(api, stoppingToken);
        _sessions[current] = session;
        try
        {
            await PollAsync(current, session, stoppingToken);
        }
        finally
        {
            _sessions.TryRemove(current, out _);
            // Drain an in-flight manual action before disposing the shared HTTP client.
            await session.Gate.WaitAsync();
            session.Gate.Release();
        }
    }

    private async Task PollAsync(SettingsDto current, Session session, CancellationToken stoppingToken)
    {
        var api = session.Api;
        var loggedIn = false;
        var processed = new HashSet<string>();
        var label = $"{current.Title} ({current.ServerBaseEndPoint})";
        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = TimeSpan.FromSeconds(5);
            await session.Gate.WaitAsync(stoppingToken);
            try
            {
                var login = current.UseApiKey || loggedIn
                    ? null : await api.Login(current.Username, current.Password, stoppingToken);
                if (login is { Success: false })
                {
                    Report(current, ConnectionState.Retrying, login.Message);
                    await events.RecordAsync(GovernorLogLevel.Warning, label, login.Message, stoppingToken);
                    delay = TimeSpan.FromSeconds(10);
                }
                else
                {
                    await ScanAsync(api, current, processed, label, stoppingToken);
                    if (!loggedIn)
                        await events.RecordAsync(GovernorLogLevel.Information, label,
                            "Connected to qBittorrent.", stoppingToken);
                    loggedIn = true;
                }
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                Report(current, ConnectionState.Retrying, ex is UnauthorizedAccessException
                    ? ex.Message : "Could not read qBittorrent data.");
                logger.LogWarning(ex, "qBittorrent scan failed.");
                await events.RecordAsync(GovernorLogLevel.Warning, label,
                    "Connection or scan failed. Retrying in 10 seconds.", stoppingToken);
                loggedIn = false;
                delay = TimeSpan.FromSeconds(10);
            }
            finally
            {
                session.Gate.Release();
            }
            await Task.Delay(delay, stoppingToken);
        }
    }

    private async Task ScanAsync(QbitService api, SettingsDto current, HashSet<string> processed, string label, CancellationToken token)
    {
        var torrents = await api.GetTorrentList(token: token)
            ?? throw new InvalidOperationException("Could not load torrents.");
        var transferTask = api.GetGlobalTransferInfo(token);
        var spaceTask = api.GetFreeSpaceAsync(token);
        await Task.WhenAll(transferTask, spaceTask);
        var transfer = await transferTask;
        var remaining = torrents.OfType<TorrentInfo>().Sum(item => Math.Max(0, item.AmountLeft));
        _status[current] = new(current.Id, current.Title, current.ServerBaseEndPoint,
            ConnectionState.Connected, DateTimeOffset.UtcNow, null,
            transfer?.DownloadInfoSpeed, transfer?.UploadInfoSpeed,
            CompletedHashes(torrents).Count(), remaining, await spaceTask);
        if (current.FilterFiles)
            await SkipFilesAsync(api, current, torrents, processed, label, token);
    }

    private async Task<int> SkipFilesAsync(QbitService api, SettingsDto current, List<TorrentInfo?> torrents,
        HashSet<string>? processed, string label, CancellationToken token)
    {
        var count = 0;
        var active = torrents
            .Where(t => t != null && !string.IsNullOrWhiteSpace(t.Hash) && t.Progress < 1)
            .Select(t => t!.Hash)
            .ToHashSet();
        processed?.IntersectWith(active);

        foreach (var hash in active)
        {
            token.ThrowIfCancellationRequested();
            if (!settings.Current.Instances.Contains(current)) throw new InvalidOperationException("Settings changed.");
            if (processed?.Contains(hash) == true) continue;

            var files = await api.GetTorrentContents(new TorrentContentsQuery { Hash = hash }, token);
            // Magnet links can appear before their file metadata is available.
            if (files == null) throw new InvalidOperationException("Could not load files.");
            if (files.Count == 0) continue;

            var skipIds = files
                .OfType<TorrentFile>()
                .Where(file => file.Priority != TorrentFile.FilePriority.DoNotDownload && Matches(file, current))
                .Select(file => file.Index)
                .ToList();

            if (skipIds.Count > 0)
            {
                token.ThrowIfCancellationRequested();
                if (!settings.Current.Instances.Contains(current)) throw new InvalidOperationException("Settings changed.");
                var result = await api.SetMultipleFilePriorities(hash, skipIds,
                    (int)TorrentFile.FilePriority.DoNotDownload, token);
                if (result != "success")
                {
                    if (processed == null)
                        throw new InvalidOperationException($"Could not update {hash}.");
                    await events.RecordAsync(GovernorLogLevel.Warning, label,
                        $"Could not update {hash}. Will retry.", token);
                    continue;
                }

                count += skipIds.Count;
                await events.RecordAsync(GovernorLogLevel.Information, label,
                    $"Skipped {skipIds.Count} file(s) in {hash}.", token);
            }
            processed?.Add(hash);
        }
        return count;
    }

    private static bool Matches(TorrentFile file, SettingsDto settings)
    {
        if (file.Size < settings.MinFileSizeFilter * 1_000_000L) return true;

        var name = Path.GetFileName(file.Name);
        return settings.ExtFilters.Any(filter =>
            !string.IsNullOrWhiteSpace(filter) &&
            (filter.StartsWith('.') ? name.EndsWith(filter, StringComparison.OrdinalIgnoreCase)
                : name.Contains(filter, StringComparison.OrdinalIgnoreCase)));
    }
}
