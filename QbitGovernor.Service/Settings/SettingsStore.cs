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
    private SettingsDto _current;

    public SettingsStore(IOptions<AppSettings> seed, IHostEnvironment env, ILogger<SettingsStore> logger)
    {
        _logger = logger;
        _filePath = Path.Combine(env.ContentRootPath, "governor-settings.json");
        _current = LoadOrSeed(seed.Value);
    }

    public SettingsDto Current => _current;

    public event EventHandler<SettingsDto>? Changed;

    public async Task<SettingsDto> UpdateAsync(SettingsDto next, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(next);

        // Defensive copy so callers can't mutate our state after handing it over.
        var snapshot = Clone(next);

        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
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

    private SettingsDto LoadOrSeed(AppSettings seed)
    {
        if (System.IO.File.Exists(_filePath))
        {
            try
            {
                var json = System.IO.File.ReadAllText(_filePath);
                var loaded = JsonSerializer.Deserialize<SettingsDto>(json, JsonOptions);
                if (loaded is not null)
                {
                    _logger.LogInformation("Loaded runtime settings from {Path}.", _filePath);
                    return loaded;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to read {Path}; falling back to appsettings.json.", _filePath);
            }
        }

        return new SettingsDto
        {
            Title = seed.Title,
            ServerBaseEndPoint = seed.ServerBaseEndPoint,
            Username = seed.Username,
            Password = seed.Password,
            MinFileSizeFilter = seed.minFileSizeFilter,
            ExtFilters = seed.extFilters?.ToList() ?? new List<string>()
        };
    }

    private async Task PersistAsync(SettingsDto value, CancellationToken cancellationToken)
    {
        try
        {
            var tempPath = _filePath + ".tmp";
            await using (var stream = System.IO.File.Create(tempPath))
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

    private static SettingsDto Clone(SettingsDto value) => new()
    {
        Title = value.Title,
        ServerBaseEndPoint = value.ServerBaseEndPoint,
        Username = value.Username,
        Password = value.Password,
        MinFileSizeFilter = value.MinFileSizeFilter,
        ExtFilters = value.ExtFilters?.ToList() ?? new List<string>()
    };
}
