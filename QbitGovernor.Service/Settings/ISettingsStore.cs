using QbitGovernor.Shared.Models;

namespace QbitGovernor.Service.Settings;

/// <summary>
/// Mutable runtime store for the governor's user-editable settings. Changes are
/// persisted to disk and broadcast to subscribers so the worker and SignalR hub
/// can react.
/// </summary>
public interface ISettingsStore
{
    GovernorSettings Current { get; }

    Task<GovernorSettings> UpdateAsync(GovernorSettings next, CancellationToken cancellationToken = default);

    event EventHandler<GovernorSettings>? Changed;
}
