using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.SignalR.Client;
using QbitGovernor.Shared.Hubs;
using QbitGovernor.Shared.Models;

namespace QbitGovernor.Client.Services;

/// <summary>
/// Singleton wrapper around the SignalR connection so any page can subscribe
/// to settings/log updates without re-establishing connections.
/// </summary>
public sealed class GovernorHubClient : IAsyncDisposable
{
    private readonly HubConnection _connection;

    public GovernorHubClient(NavigationManager nav)
    {
        _connection = new HubConnectionBuilder()
            .WithUrl(nav.ToAbsoluteUri(HubConstants.HubPath))
            .WithAutomaticReconnect()
            .Build();

        _connection.On(HubConstants.Client.ShuttingDown, () =>
        {
            ShuttingDown = true;
            ConnectionStateChanged?.Invoke(_connection.State);
        });

        _connection.On<GovernorSettings>(HubConstants.Client.SettingsUpdated, dto =>
        {
            SettingsUpdated?.Invoke(dto);
        });

        _connection.On<GovernorSettings>(HubConstants.Client.SettingsSaved, dto =>
        {
            SettingsSaved?.Invoke(dto);
        });

        _connection.On<LogEntryDto>(HubConstants.Client.LogEntryAppended, dto =>
        {
            LogEntryAppended?.Invoke(dto);
        });

        _connection.Reconnecting += _ =>
        {
            ConnectionStateChanged?.Invoke(_connection.State);
            return Task.CompletedTask;
        };
        _connection.Reconnected += _ =>
        {
            ConnectionStateChanged?.Invoke(_connection.State);
            return Task.CompletedTask;
        };
        _connection.Closed += _ =>
        {
            ConnectionStateChanged?.Invoke(_connection.State);
            return Task.CompletedTask;
        };
    }

    public bool ShuttingDown { get; private set; }
    public HubConnectionState State => _connection.State;

    public event Action<GovernorSettings>? SettingsUpdated;
    public event Action<GovernorSettings>? SettingsSaved;
    public event Action<LogEntryDto>? LogEntryAppended;
    public event Action<HubConnectionState>? ConnectionStateChanged;

    public async Task EnsureStartedAsync(CancellationToken cancellationToken = default)
    {
        if (_connection.State == HubConnectionState.Disconnected)
        {
            await _connection.StartAsync(cancellationToken).ConfigureAwait(false);
            ConnectionStateChanged?.Invoke(_connection.State);
        }
    }

    public Task<ConnectionTestResult> TestConnectionAsync(ConnectionTestRequest request) =>
        _connection.InvokeAsync<ConnectionTestResult>(HubConstants.Server.TestConnection, request);

    public Task<GovernorStatus> GetStatusAsync(CancellationToken token) =>
        _connection.InvokeAsync<GovernorStatus>(HubConstants.Server.GetStatus, token);

    public Task<TorrentActionResult> RunTorrentActionAsync(InstanceStatus instance, TorrentAction action) =>
        _connection.InvokeAsync<TorrentActionResult>(HubConstants.Server.RunTorrentAction,
            instance.Id, instance.Endpoint, action);

    public Task<GovernorStatus> SetMonitoringAsync(bool enabled) =>
        _connection.InvokeAsync<GovernorStatus>(HubConstants.Server.SetMonitoring, enabled);

    public Task ShutdownAsync() => _connection.InvokeAsync(HubConstants.Server.Shutdown);

    public Task<GovernorSettings> GetSettingsAsync(CancellationToken cancellationToken = default) =>
        _connection.InvokeAsync<GovernorSettings>(HubConstants.Server.GetSettings, cancellationToken);

    public Task<GovernorSettings> SaveSettingsAsync(GovernorSettings next, CancellationToken cancellationToken = default) =>
        _connection.InvokeAsync<GovernorSettings>(HubConstants.Server.SaveSettings, next, cancellationToken);

    public Task<List<LogEntryDto>> GetRecentLogsAsync(int max = 200, CancellationToken cancellationToken = default) =>
        _connection.InvokeAsync<List<LogEntryDto>>(HubConstants.Server.GetRecentLogs, max, cancellationToken);

    public async ValueTask DisposeAsync()
    {
        await _connection.DisposeAsync().ConfigureAwait(false);
    }
}
