using QbitApi.Library;
using QbitApi.Library.Queries;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Web;

namespace QbitGovernor.Service
{
    public class QbitService
    {
        private readonly HttpClient _client;
        private string? _cookie;

        public QbitService(HttpClient client)
        {
            _client = client;
        }

        public async Task<bool> Login(string username, string password)
        {
            _client.DefaultRequestHeaders.Clear();

            try
            {
                var formData = new List<KeyValuePair<string, string>>();
                formData.Add(new KeyValuePair<string, string>("username", username));
                formData.Add(new KeyValuePair<string, string>("password", password));
                var content = new FormUrlEncodedContent(formData);


                var response = await _client.PostAsync("api/v2/auth/login", content);

                if (!response.IsSuccessStatusCode) return false;


                IEnumerable<string> cookies = response.Headers.SingleOrDefault(header => header.Key == "Set-Cookie").Value;

                _cookie = response.Headers.GetValues("Set-Cookie").FirstOrDefault();

                _client.DefaultRequestHeaders.Add("Cookie", _cookie);

                return true;
                //var result = JsonSerializer.Deserialize<GlobalTransferInfo>(response);
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        public async Task<string> Logout()
        {
            try
            {
                var response = await _client.PostAsync("api/v2/auth/logout", null);

                if (!response.IsSuccessStatusCode) return "failed";


                return "success";
            }
            catch (Exception ex)
            {
                return "failed:" + ex;
            }
        }


        public async Task<GlobalTransferInfo?> GetGlobalTransferInfo()
        {
            try
            {
                var response = await _client.GetFromJsonAsync<GlobalTransferInfo>("api/v2/transfer/info");
                return response;
            }
            catch (Exception ex)
            {
                return null;
            }
        }
        public async Task<List<TorrentInfo?>> GetTorrentList(TorrentListQuery? input = null)
        {
            if (_client.BaseAddress != null)
            {
                try
                {
                    UriBuilder builder = new UriBuilder(_client.BaseAddress);
                    builder.Path = "api/v2/torrents/info";
                    builder.Query = input?.ToString() ?? "";
                    var response = await _client.GetFromJsonAsync<List<TorrentInfo?>>(builder.Uri);




                    return response;
                }
                catch (Exception ex)
                {
                    return null;
                }
            }
            else
            {
                return null;
            }
        }
        public async Task<List<TorrentFile?>> GetTorrentContents(TorrentContentsQuery input)
        {
            if (_client.BaseAddress != null)
            {
                try
                {
                    UriBuilder builder = new UriBuilder(_client.BaseAddress);
                    builder.Path = "api/v2/torrents/files";
                    builder.Query = input.ToString();
                    var response = await _client.GetFromJsonAsync<List<TorrentFile?>>(builder.Uri);

                    return response;
                }
                catch (Exception ex)
                {
                    return null;
                }
            }
            else
            {
                return null;
            }
        }

        //per torrent, can do do for multiple files at the same time
        public async Task<string> SetFilePriority(string hash, int index)
        {
            if (_client.BaseAddress != null)
            {
                try
                {
                    var formData = new List<KeyValuePair<string, string>>();
                    formData.Add(new KeyValuePair<string, string>("hash", hash));
                    formData.Add(new KeyValuePair<string, string>("id", index.ToString()));
                    var content = new FormUrlEncodedContent(formData);


                    UriBuilder builder = new UriBuilder(_client.BaseAddress);
                    builder.Path = "api/v2/torrents/filePrio";
                    var response = await _client.PostAsync(builder.Uri, content);

                    return "success";
                }
                catch (Exception ex)
                {
                    return "failed";
                }
            }
            else
            {
                return "failed";
            }
        }
        public async Task<string> SetMultipleFilePriorities(string hash, List<int> indexes, int priority)
        {
            if (_client.BaseAddress != null)
            {
                try
                {
                    string index = string.Join('|', indexes);
                    var formData = new List<KeyValuePair<string, string>>();
                    formData.Add(new KeyValuePair<string, string>("hash", hash));
                    formData.Add(new KeyValuePair<string, string>("id", index));
                    formData.Add(new KeyValuePair<string, string>("priority", priority.ToString()));
                    var content = new FormUrlEncodedContent(formData);


                    UriBuilder builder = new UriBuilder(_client.BaseAddress);
                    builder.Path = "api/v2/torrents/filePrio";
                    var response = await _client.PostAsync(builder.Uri, content);

                    return "success";
                }
                catch (Exception ex)
                {
                    return "failed";
                }
            }
            else
            {
                return "failed";
            }
        }
    }
}
