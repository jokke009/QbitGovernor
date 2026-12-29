namespace QbitGovernor.Shared.Hubs;

/// <summary>
/// Hub route and method names shared by client and server so we have a single
/// source of truth for SignalR string keys.
/// </summary>
public static class HubConstants
{
    public const string HubPath = "/governorHub";

    /// <summary>Methods the server exposes (called by the client).</summary>
    public static class Server
    {
        public const string TestConnection = nameof(TestConnection);
        public const string SetMonitoring = nameof(SetMonitoring);
        public const string Shutdown = nameof(Shutdown);
        public const string RunTorrentAction = nameof(RunTorrentAction);
        public const string GetStatus = nameof(GetStatus);
        public const string GetSettings = nameof(GetSettings);
        public const string SaveSettings = nameof(SaveSettings);
        public const string GetRecentLogs = nameof(GetRecentLogs);
    }

    /// <summary>Methods the client exposes (invoked by the server).</summary>
    public static class Client
    {
        public const string ShuttingDown = nameof(ShuttingDown);
        public const string SettingsUpdated = nameof(SettingsUpdated);
        public const string LogEntryAppended = nameof(LogEntryAppended);
        public const string SettingsSaved = nameof(SettingsSaved);
    }
}
