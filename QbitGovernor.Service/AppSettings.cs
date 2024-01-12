
namespace QbitGovernor.Service
{
    public class AppSettings
    {
        public const string Config = "Config";

        public string Title { get; set; } = "Invalid settings file or no file load";

        public string ServerBaseEndPoint { get; set; } = "http://127.0.0.1:8080";

        public string Username { get; set; } = String.Empty;
        public string Password { get; set; } = String.Empty;

        public int minFileSizeFilter { get; set; }

        public List<string> extFilters { get; set; } = new List<string>();


    }


}
