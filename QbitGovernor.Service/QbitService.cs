using QbitApi.Library;
using QbitApi.Library.Queries;
using System.Net.Http.Json;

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

        public async Task<string> Login(string username, string password)
        {
            _client.DefaultRequestHeaders.Clear();

            try
            {
                var formData = new List<KeyValuePair<string, string>>();
                formData.Add(new KeyValuePair<string, string>("username", username));
                formData.Add(new KeyValuePair<string, string>("password", password));
                var content = new FormUrlEncodedContent(formData);


                var response = await _client.PostAsync("api/v2/auth/login", content);

                if (!response.IsSuccessStatusCode) return "failed";


                IEnumerable<string> cookies = response.Headers.SingleOrDefault(header => header.Key == "Set-Cookie").Value;

                _cookie = response.Headers.GetValues("Set-Cookie").FirstOrDefault();

                _client.DefaultRequestHeaders.Add("Cookie", _cookie);

                return "success";
                //var result = JsonSerializer.Deserialize<GlobalTransferInfo>(response);
            }
            catch (Exception ex)
            {
                return "failed:" + ex;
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
        public async Task<string> SetFilePriority(TorrentContentsQuery input)
        {
            if (_client.BaseAddress != null)
            {
                try
                {
                    UriBuilder builder = new UriBuilder(_client.BaseAddress);
                    builder.Path = "api/v2/torrents/filePrio";
                    builder.Query = input.ToString();
                    var response = await _client.PostAsync(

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
