using QbitGovernor.Shared.Models;

namespace QbitGovernor.Service.Events;

/// <summary>
/// Records governor-relevant events (login attempts, auto-cleanup runs, etc.)
/// into an in-memory ring buffer and pushes them to SignalR subscribers.
/// </summary>
public interface IGovernorEvents
{
    Task RecordAsync(GovernorLogLevel level, string category, string message, CancellationToken cancellationToken = default);

    IReadOnlyList<LogEntryDto> GetRecent(int max = 200);
}
