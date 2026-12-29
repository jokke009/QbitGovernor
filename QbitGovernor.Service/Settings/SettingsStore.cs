using System.Text.Json;
using Microsoft.Extensions.Options;
using QbitGovernor.Shared.Models;

namespace QbitGovernor.Service.Settings;

/// <summary>
/// File-backed implementation of <see cref="ISettingsStore"/>. On startup the
/// runtime overlay file (governor-settings.json) is preferred; if absent we
/// seed from the bound <see cref="AppSettings"/> snapshot.
/// </summary>
public sealed class SettingsStore : ISettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly string _filePath;
    private readonly ILogger<SettingsStore> _logger;
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private volatile GovernorSettings _current;

    public SettingsStore(IOptions<AppSettings> seed, IHostEnvironment env, IConfiguration configuration, ILogger<SettingsStore> logger)
    {
        _logger = logger;
        var directory = configuration["QBITGOVERNOR_DATA_DIR"];
        if (string.IsNullOrWhiteSpace(directory))
            directory = env.ContentRootPath;
        else if (OperatingSystem.IsWindows())
            Directory.CreateDirectory(directory);
        else
            Directory.CreateDirectory(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        _filePath = Path.Combine(directory, "governor-settings.json");
        _current = LoadOrSeed(seed.Value);
    }

    public GovernorSettings Current => _current;

    public event EventHandler<GovernorSettings>? Changed;

    public async Task<GovernorSettings> UpdateAsync(GovernorSettings next, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(next);

        // Defensive copy so callers can't mutate our state after handing it over.
        var snapshot = JsonSerializer.Deserialize<GovernorSettings>(JsonSerializer.SerializeToUtf8Bytes(next))!;

        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var endpoints = new HashSet<Uri>();
            var ids = new HashSet<Guid>();
            foreach (var instance in snapshot.Instances)
            {
                if (instance == null || !instance.ValidEndpoint() || !ids.Add(instance.Id) ||
                    !endpoints.Add(new Uri(instance.ServerBaseEndPoint)) ||
                    string.IsNullOrWhiteSpace(instance.Title) || instance.MinFileSizeFilter < 0)
                    throw new ArgumentException("Invalid or duplicate instance.");

                var previous = _current.Instances.Find(item => item.Id == instance.Id);
                if (string.IsNullOrEmpty(instance.Password) && previous != null &&
                    previous.ServerBaseEndPoint == instance.ServerBaseEndPoint &&
                    previous.Username == instance.Username)
                    instance.Password = previous.Password;

                instance.ApiKey = instance.ApiKey?.Trim() ?? "";
                if (instance.ApiKey.Length == 0 && previous != null &&
                    previous.ServerBaseEndPoint == instance.ServerBaseEndPoint)
                    instance.ApiKey = previous.ApiKey;

                instance.HasApiKey = !string.IsNullOrEmpty(instance.ApiKey);
                if (instance.HasApiKey && !SettingsDto.ValidApiKey(instance.ApiKey))
                    throw new ArgumentException("Invalid qBittorrent API key.");

                instance.HasPassword = !string.IsNullOrEmpty(instance.Password);
                if (instance.Enabled && (instance.UseApiKey ? !instance.HasApiKey :
                    !instance.HasPassword || string.IsNullOrWhiteSpace(instance.Username)))
                    throw new ArgumentException("Credentials required for enabled instances.");

                instance.ExtFilters = instance.ExtFilters?.Where(x => !string.IsNullOrWhiteSpace(x))
                    .Select(x => x.Trim()).ToList() ?? [];
            }
            await PersistAsync(snapshot, cancellationToken).ConfigureAwait(false);
            _current = snapshot;
        }
        finally
        {
            _writeLock.Release();
        }

        try
        {
            Changed?.Invoke(this, snapshot);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Settings change handler threw.");
        }

        return snapshot;
    }

    private GovernorSettings LoadOrSeed(AppSettings seed)
    {
        if (System.IO.File.Exists(_filePath))
        {
            try
            {
                var json = System.IO.File.ReadAllText(_filePath);
                using var document = JsonDocument.Parse(json);
                if (document.RootElement.TryGetProperty("instances", out _))
                    return JsonSerializer.Deserialize<GovernorSettings>(json, JsonOptions)!;

                var loaded = JsonSerializer.Deserialize<SettingsDto>(json, JsonOptions);
                if (loaded is not null)
                {
                    _logger.LogInformation("Loaded runtime settings from {Path}.", _filePath);
                    loaded.Enabled = !string.IsNullOrEmpty(loaded.Password);
                    loaded.FilterFiles = true;
                    return new GovernorSettings { Instances = [loaded] };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to read {Path}; falling back to appsettings.json.", _filePath);
            }
        }

        return new GovernorSettings
        {
            Instances = [new SettingsDto
            {
                Enabled = !string.IsNullOrEmpty(seed.Password),
                FilterFiles = !string.IsNullOrEmpty(seed.Password),
                Title = "Local",
                ServerBaseEndPoint = seed.ServerBaseEndPoint,
                Username = seed.Username,
                Password = seed.Password,
                MinFileSizeFilter = seed.minFileSizeFilter,
                ExtFilters = seed.extFilters?.ToList() ?? new List<string>()
            }]
        };
    }

    private async Task PersistAsync(GovernorSettings value, CancellationToken cancellationToken)
    {
        try
        {
            var tempPath = _filePath + ".tmp";
            var options = new FileStreamOptions { Mode = FileMode.Create, Access = FileAccess.Write };
            if (!OperatingSystem.IsWindows())
            {
                options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
                if (System.IO.File.Exists(tempPath))
                    System.IO.File.SetUnixFileMode(tempPath, options.UnixCreateMode.Value);
            }
            await using (var stream = new FileStream(tempPath, options))
            {
                await JsonSerializer.SerializeAsync(stream, value, JsonOptions, cancellationToken).ConfigureAwait(false);
            }
            System.IO.File.Move(tempPath, _filePath, overwrite: true);
            _logger.LogInformation("Persisted runtime settings to {Path}.", _filePath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to persist runtime settings to {Path}.", _filePath);
            throw;
        }
    }

}
