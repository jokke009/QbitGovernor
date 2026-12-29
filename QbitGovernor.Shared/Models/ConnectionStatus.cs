namespace QbitGovernor.Shared.Models;

public sealed record ConnectionTestRequest(Guid Id, string Endpoint, string Username, string Password, bool UseApiKey, string ApiKey);
public sealed record ConnectionTestResult(bool Success, string Message);

public enum ConnectionState { Disabled, Stopped, Checking, Connected, Retrying }

public sealed record InstanceStatus(
    Guid Id, string Title, string Endpoint, ConnectionState State,
    DateTimeOffset? LastCheck, string? Detail, long? DownloadSpeed = null, long? UploadSpeed = null,
    int? CompletedCount = null, long? RemainingBytes = null, long? FreeSpaceBytes = null);

public sealed record GovernorStatus(bool Monitoring, IReadOnlyList<InstanceStatus> Instances);

public enum TorrentAction { SkipFiles, RemoveCompleted }
public sealed record TorrentActionResult(bool Success, string Message);
