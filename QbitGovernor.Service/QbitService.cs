using QbitApi.Library;
using System;
using System.Net.Http.Json;
using System.Web;

namespace QbitGovernor.Service
{
    public  class QbitService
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
                var response = await _client.PostAsync("api/v2/auth/logout",null);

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
        public async Task<List<TorrentInfo?>> GetTorrentList()
        {
            try
            {
                var test = _client.BaseAddress;
                UriBuilder builder = new UriBuilder(test);
                builder.Path = "api/v2/torrents/info";
                var paramValues = HttpUtility.ParseQueryString(string.Empty);
                paramValues.Add("filter", "downloading");
                builder.Query = paramValues.ToString();
                // var response = await _client.GetFromJsonAsync<List<TorrentInfo?>>("api/v2/torrents/info");3
                var response = await _client.GetFromJsonAsync<List<TorrentInfo?>>(builder.Uri);
                //var requestUri = QueryHelpers.AddQueryString("something", queryString);

                //Uri test = new Uri()
                return response;
            }
            catch (Exception ex)
            {
                return null;
            }
        }
    }
}
