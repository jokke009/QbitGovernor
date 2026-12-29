using System.Net.Http.Json;
using System.Text.Json.Serialization;
using QbitApi.Library;
using QbitApi.Library.Queries;
using QbitGovernor.Shared.Models;


namespace QbitGovernor.Service
{
    public sealed class QbitService : IDisposable
    {
        private readonly HttpClient _client;
        private readonly ILogger _logger;
        private int _syncRevision;
        private long? _freeSpaceBytes;

        private sealed record MainData(
            int Rid,
            [property: JsonPropertyName("full_update")] bool FullUpdate,
            [property: JsonPropertyName("server_state")] ServerState? ServerState);

        private sealed record ServerState(
            [property: JsonPropertyName("free_space_on_disk")] long? FreeSpaceBytes);

        public QbitService(string endpoint, ILogger logger, string? apiKey = null)
        {
            _logger = logger;
            _client = new HttpClient(new SocketsHttpHandler
            {
                UseCookies = apiKey == null,
                AllowAutoRedirect = false,
                PooledConnectionLifetime = TimeSpan.FromMinutes(2)
            })
            {
                BaseAddress = new Uri(endpoint.TrimEnd('/') + "/"),
                Timeout = TimeSpan.FromSeconds(15)
            };
            _client.DefaultRequestHeaders.UserAgent.ParseAdd("QbitGovernor");
            if (apiKey != null)
                _client.DefaultRequestHeaders.Authorization = new("Bearer", apiKey);
        }

        public void Dispose() => _client.Dispose();

        private Uri BuildUri(string path, string? query = null) =>
            new UriBuilder(new Uri(_client.BaseAddress!, path)) { Query = query }.Uri;

        public async Task<ConnectionTestResult> Login(string username, string password, CancellationToken token = default)
        {
            try
            {
                var formData = new List<KeyValuePair<string, string>>
                {
                    new("username", username),
                    new("password", password)
                };
                using var content = new FormUrlEncodedContent(formData);

                using var response = await _client.PostAsync(BuildUri("api/v2/auth/login"), content, token);

                if (!response.IsSuccessStatusCode)
                    return new(false, $"Login returned HTTP {(int)response.StatusCode}. Check the Web UI address and access settings.");

                // qBittorrent returns "Ok." on success and "Fails." on bad credentials,
                // even with a 200 status, so inspect the body too. The SID cookie is
                // stored automatically by the handler's CookieContainer (UseCookies=true).
                var body = await response.Content.ReadAsStringAsync(token);
                return body.Trim() switch
                {
                    "Ok." => new(true, "Logged in."),
                    "Fails." => new(false, "Login rejected. Check the username and password."),
                    _ => new(false, "Unexpected login response. Check the qBittorrent Web UI address.")
                };
            }
            catch (Exception ex)
            {
                token.ThrowIfCancellationRequested();
                _logger.LogWarning(ex, "Login request to qBittorrent failed.");
                return new(false, "Cannot reach qBittorrent. Check the address, port and protocol.");
            }
        }

        public async Task<string> Logout(CancellationToken token = default)
        {
            try
            {
                using var response = await _client.PostAsync(BuildUri("api/v2/auth/logout"), null, token);
                return response.IsSuccessStatusCode ? "success" : "failed";
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Logout request to qBittorrent failed.");
                return "failed";
            }
        }

        public async Task<long?> GetFreeSpaceAsync(CancellationToken token)
        {
            try
            {
                var uri = BuildUri("api/v2/sync/maindata", $"rid={_syncRevision}");
                var update = await _client.GetFromJsonAsync<MainData>(uri, token);
                if (update != null)
                {
                    // Partial responses omit unchanged values. A full update replaces the snapshot.
                    _syncRevision = update.Rid;
                    var bytes = update.ServerState?.FreeSpaceBytes;
                    if (update.FullUpdate || bytes.HasValue)
                        _freeSpaceBytes = bytes >= 0 ? bytes : null;
                    return _freeSpaceBytes;
                }
            }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                _logger.LogWarning(ex, "Could not read qBittorrent free space.");
            }

            _syncRevision = 0;
            _freeSpaceBytes = null;
            return null;
        }

        public async Task<GlobalTransferInfo?> GetGlobalTransferInfo(CancellationToken token = default)
        {
            try
            {
                return await _client.GetFromJsonAsync<GlobalTransferInfo>(BuildUri("api/v2/transfer/info"), token);
            }
            catch (Exception ex)
            {
                token.ThrowIfCancellationRequested();
                _logger.LogWarning(ex, "GetGlobalTransferInfo failed.");
                return null;
            }
        }

        public async Task<List<TorrentInfo?>?> GetTorrentList(TorrentListQuery? input = null, CancellationToken token = default)
        {
            try
            {
                var uri = BuildUri("api/v2/torrents/info", input?.ToString());
                return await _client.GetFromJsonAsync<List<TorrentInfo?>>(uri, token);
            }
            catch (HttpRequestException ex) when (ex.StatusCode is System.Net.HttpStatusCode.Unauthorized
                or System.Net.HttpStatusCode.Forbidden && _client.DefaultRequestHeaders.Authorization != null)
            {
                throw new UnauthorizedAccessException("API key rejected. Check the key and qBittorrent version.", ex);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "GetTorrentList failed.");
                return null;
            }
        }

        public async Task<List<TorrentFile?>?> GetTorrentContents(TorrentContentsQuery input, CancellationToken token = default)
        {
            try
            {
                var uri = BuildUri("api/v2/torrents/files", input.ToString());
                return await _client.GetFromJsonAsync<List<TorrentFile?>>(uri, token);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "GetTorrentContents failed.");
                return null;
            }
        }

        public async Task<string> SetFilePriority(string hash, int index, int priority, CancellationToken token = default)
        {
            try
            {
                var formData = new List<KeyValuePair<string, string>>
                {
                    new("hash", hash),
                    new("id", index.ToString()),
                    new("priority", priority.ToString())
                };
                using var content = new FormUrlEncodedContent(formData);

                using var response = await _client.PostAsync(BuildUri("api/v2/torrents/filePrio"), content, token);
                return response.IsSuccessStatusCode ? "success" : "failed";
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "SetFilePriority failed for hash {Hash}.", hash);
                return "failed";
            }
        }

        public async Task<string> SetMultipleFilePriorities(string hash, List<int> indexes, int priority, CancellationToken token = default)
        {
            try
            {
                var formData = new List<KeyValuePair<string, string>>
                {
                    new("hash", hash),
                    new("id", string.Join('|', indexes)),
                    new("priority", priority.ToString())
                };
                using var content = new FormUrlEncodedContent(formData);

                using var response = await _client.PostAsync(BuildUri("api/v2/torrents/filePrio"), content, token);
                return response.IsSuccessStatusCode ? "success" : "failed";
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "SetMultipleFilePriorities failed for hash {Hash}.", hash);
                return "failed";
            }
        }

        public async Task<string> DeleteTorrents(List<string> hashes, bool deleteFiles = false, CancellationToken token = default)
        {
            try
            {
                var formData = new List<KeyValuePair<string, string>>
                {
                    new("hashes", string.Join('|', hashes)),
                    new("deleteFiles", deleteFiles ? "true" : "false")
                };
                using var content = new FormUrlEncodedContent(formData);

                using var response = await _client.PostAsync(BuildUri("api/v2/torrents/delete"), content, token);
                return response.IsSuccessStatusCode ? "success" : "failed";
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "DeleteTorrents failed.");
                return "failed";
            }
        }
    }
}
