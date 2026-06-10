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

    public GovernorHub(ISettingsStore settings, IGovernorEvents events)
    {
        _settings = settings;
        _events = events;
    }

    public SettingsDto GetSettings() => _settings.Current;

    public async Task<SettingsDto> SaveSettings(SettingsDto next)
    {
        var saved = await _settings.UpdateAsync(next, Context.ConnectionAborted).ConfigureAwait(false);

        await _events.RecordAsync(
            GovernorLogLevel.Information,
            "Settings",
            $"Settings updated via web UI (endpoint={saved.ServerBaseEndPoint}, user={saved.Username}).",
            Context.ConnectionAborted).ConfigureAwait(false);

        // Tell every connected client about the change so multiple tabs stay in sync.
        await Clients.All.SendAsync(HubConstants.Client.SettingsUpdated, saved, Context.ConnectionAborted)
            .ConfigureAwait(false);

        // Direct ack to the saving caller for toast / form-state feedback.
        await Clients.Caller.SendAsync(HubConstants.Client.SettingsSaved, saved, Context.ConnectionAborted)
            .ConfigureAwait(false);

        return saved;
    }

    public IReadOnlyList<LogEntryDto> GetRecentLogs(int max = 200) => _events.GetRecent(max);
}
