using Microsoft.AspNetCore.SignalR;
using QbitGovernor.Service.Hubs;
using QbitGovernor.Shared.Hubs;
using QbitGovernor.Shared.Models;

namespace QbitGovernor.Service.Events;

/// <summary>
/// Fixed-capacity in-memory event store. Threadsafe via a lock around the
/// underlying queue; we cap to <see cref="Capacity"/> entries so a long-running
/// process can't grow memory unbounded.
/// </summary>
public sealed class GovernorEvents : IGovernorEvents
{
    public const int Capacity = 500;

    private readonly Queue<LogEntryDto> _entries = new(Capacity);
    private readonly object _gate = new();
    private readonly IHubContext<GovernorHub> _hub;
    private readonly ILogger<GovernorEvents> _logger;

    public GovernorEvents(IHubContext<GovernorHub> hub, ILogger<GovernorEvents> logger)
    {
        _hub = hub;
        _logger = logger;
    }

    public async Task RecordAsync(
        GovernorLogLevel level,
        string category,
        string message,
        CancellationToken cancellationToken = default)
    {
        var entry = new LogEntryDto
        {
            Timestamp = DateTimeOffset.UtcNow,
            Level = level,
            Category = category,
            Message = message
        };

        lock (_gate)
        {
            if (_entries.Count >= Capacity)
            {
                _entries.Dequeue();
            }
            _entries.Enqueue(entry);
        }

        try
        {
            await _hub.Clients.All.SendAsync(HubConstants.Client.LogEntryAppended, entry, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            // Broadcasting must never tear down the caller.
            _logger.LogWarning(ex, "Failed to broadcast log entry to SignalR clients.");
        }
    }

    public IReadOnlyList<LogEntryDto> GetRecent(int max = 200)
    {
        if (max <= 0) return Array.Empty<LogEntryDto>();

        lock (_gate)
        {
            var snapshot = _entries.ToArray();
            if (snapshot.Length <= max) return snapshot;
            return snapshot[^max..];
        }
    }
}
