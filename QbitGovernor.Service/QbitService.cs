using System.Net.Http.Json;
using QbitApi.Library;
using QbitApi.Library.Queries;
using QbitGovernor.Service.Settings;

namespace QbitGovernor.Service
{
    public class QbitService
    {
        private readonly HttpClient _client;
        private readonly ISettingsStore _settings;
        private readonly ILogger<QbitService> _logger;

        public QbitService(HttpClient client, ISettingsStore settings, ILogger<QbitService> logger)
        {
            _client = client;
            _settings = settings;
            _logger = logger;
        }

        private Uri BuildUri(string path, string? query = null)
        {
            var endpoint = _settings.Current.ServerBaseEndPoint;
            var baseUri = new Uri(endpoint, UriKind.Absolute);
            var builder = new UriBuilder(baseUri)
            {
                Path = path
            };
            if (!string.IsNullOrEmpty(query))
            {
                builder.Query = query;
            }
            return builder.Uri;
        }

        public async Task<bool> Login(string username, string password)
        {
            try
            {
                var formData = new List<KeyValuePair<string, string>>
                {
                    new("username", username),
                    new("password", password)
                };
                var content = new FormUrlEncodedContent(formData);

                var response = await _client.PostAsync(BuildUri("api/v2/auth/login"), content);

                if (!response.IsSuccessStatusCode) return false;

                // qBittorrent returns "Ok." on success and "Fails." on bad credentials,
                // even with a 200 status, so inspect the body too. The SID cookie is
                // stored automatically by the handler's CookieContainer (UseCookies=true).
                var body = await response.Content.ReadAsStringAsync();
                if (!string.IsNullOrEmpty(body) && body.StartsWith("Fails", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Login request to qBittorrent failed.");
                return false;
            }
        }

        public async Task<string> Logout()
        {
            try
            {
                var response = await _client.PostAsync(BuildUri("api/v2/auth/logout"), null);
                return response.IsSuccessStatusCode ? "success" : "failed";
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Logout request to qBittorrent failed.");
                return "failed";
            }
        }

        public async Task<GlobalTransferInfo?> GetGlobalTransferInfo()
        {
            try
            {
                return await _client.GetFromJsonAsync<GlobalTransferInfo>(BuildUri("api/v2/transfer/info"));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "GetGlobalTransferInfo failed.");
                return null;
            }
        }

        public async Task<List<TorrentInfo?>?> GetTorrentList(TorrentListQuery? input = null)
        {
            try
            {
                var uri = BuildUri("api/v2/torrents/info", input?.ToString());
                return await _client.GetFromJsonAsync<List<TorrentInfo?>>(uri);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "GetTorrentList failed.");
                return null;
            }
        }

        public async Task<List<TorrentFile?>?> GetTorrentContents(TorrentContentsQuery input)
        {
            try
            {
                var uri = BuildUri("api/v2/torrents/files", input.ToString());
                return await _client.GetFromJsonAsync<List<TorrentFile?>>(uri);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "GetTorrentContents failed.");
                return null;
            }
        }

        public async Task<string> SetFilePriority(string hash, int index, int priority)
        {
            try
            {
                var formData = new List<KeyValuePair<string, string>>
                {
                    new("hash", hash),
                    new("id", index.ToString()),
                    new("priority", priority.ToString())
                };
                var content = new FormUrlEncodedContent(formData);

                var response = await _client.PostAsync(BuildUri("api/v2/torrents/filePrio"), content);
                return response.IsSuccessStatusCode ? "success" : "failed";
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "SetFilePriority failed for hash {Hash}.", hash);
                return "failed";
            }
        }

        public async Task<string> SetMultipleFilePriorities(string hash, List<int> indexes, int priority)
        {
            try
            {
                var formData = new List<KeyValuePair<string, string>>
                {
                    new("hash", hash),
                    new("id", string.Join('|', indexes)),
                    new("priority", priority.ToString())
                };
                var content = new FormUrlEncodedContent(formData);

                var response = await _client.PostAsync(BuildUri("api/v2/torrents/filePrio"), content);
                return response.IsSuccessStatusCode ? "success" : "failed";
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "SetMultipleFilePriorities failed for hash {Hash}.", hash);
                return "failed";
            }
        }

        public async Task<string> DeleteTorrents(List<string> hashes, bool deleteFiles = false)
        {
            try
            {
                var formData = new List<KeyValuePair<string, string>>
                {
                    new("hashes", string.Join('|', hashes)),
                    new("deleteFiles", deleteFiles ? "true" : "false")
                };
                var content = new FormUrlEncodedContent(formData);

                var response = await _client.PostAsync(BuildUri("api/v2/torrents/delete"), content);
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
