using Microsoft.AspNetCore.SignalR;
using QbitGovernor.Service.Events;
using QbitGovernor.Service.Settings;
using QbitGovernor.Shared.Hubs;
using QbitGovernor.Shared.Models;

namespace QbitGovernor.Service.Hubs;

public class GovernorHub : Hub
{
    private readonly ISettingsStore _settings;
    private readonly IGovernorEvents _events;

    private readonly Worker _worker;
    private readonly IHostApplicationLifetime _lifetime;

    public GovernorHub(ISettingsStore settings, IGovernorEvents events, Worker worker, IHostApplicationLifetime lifetime)
    {
        _settings = settings;
        _events = events;
        _worker = worker;
        _lifetime = lifetime;
    }

    public Task<ConnectionTestResult> TestConnection(ConnectionTestRequest request) =>
        _worker.TestConnectionAsync(request, Context.ConnectionAborted);

    public GovernorStatus GetStatus() => _worker.GetStatus();

    public Task<TorrentActionResult> RunTorrentAction(Guid instanceId, string endpoint, TorrentAction action)
    {
        RequireLocalClient();
        return _worker.RunTorrentActionAsync(instanceId, endpoint, action, Context.ConnectionAborted);
    }

    public Task<GovernorStatus> SetMonitoring(bool enabled)
    {
        RequireLocalClient();
        return _worker.SetMonitoringAsync(enabled, Context.ConnectionAborted);
    }

    public async Task Shutdown()
    {
        RequireLocalClient();
        await _worker.SetMonitoringAsync(false, Context.ConnectionAborted);
        await Clients.All.SendAsync(HubConstants.Client.ShuttingDown);
        _lifetime.StopApplication();
    }

    private void RequireLocalClient()
    {
        var address = Context.GetHttpContext()?.Connection.RemoteIpAddress;
        if (address == null || !System.Net.IPAddress.IsLoopback(address))
            throw new HubException("Service controls require a local connection.");
    }

    public GovernorSettings GetSettings() => Redact(_settings.Current);

    private static GovernorSettings Redact(GovernorSettings value) => new()
    {
        Instances = value.Instances.Select(item => new SettingsDto
        {
            Id = item.Id,
            Title = item.Title,
            ServerBaseEndPoint = item.ServerBaseEndPoint,
            UseApiKey = item.UseApiKey,
            HasApiKey = !string.IsNullOrEmpty(item.ApiKey),
            Username = item.Username,
            HasPassword = !string.IsNullOrEmpty(item.Password),
            Enabled = item.Enabled,
            FilterFiles = item.FilterFiles,
            MinFileSizeFilter = item.MinFileSizeFilter,
            ExtFilters = item.ExtFilters
        }).ToList()
    };

    public async Task<GovernorSettings> SaveSettings(GovernorSettings next)
    {
        var saved = Redact(await _settings.UpdateAsync(next, Context.ConnectionAborted));

        await _events.RecordAsync(
            GovernorLogLevel.Information,
            "Settings",
            $"Settings updated via web UI ({saved.Instances.Count} instances).",
            Context.ConnectionAborted).ConfigureAwait(false);

        // Tell every connected client about the change so multiple tabs stay in sync.
        await Clients.Others.SendAsync(HubConstants.Client.SettingsUpdated, saved, Context.ConnectionAborted)
            .ConfigureAwait(false);

        // Direct ack to the saving caller for toast / form-state feedback.
        await Clients.Caller.SendAsync(HubConstants.Client.SettingsSaved, saved, Context.ConnectionAborted)
            .ConfigureAwait(false);

        return saved;
    }

    public IReadOnlyList<LogEntryDto> GetRecentLogs(int max = 200) => _events.GetRecent(max);
}
