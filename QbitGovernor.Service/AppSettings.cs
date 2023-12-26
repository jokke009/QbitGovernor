
namespace QbitGovernor.Service
{
    public class AppSettings
    {
        public const string Config = "Config";

        public string Title { get; set; } = "Invalid settings file or no file load";

        public string Username { get; set; } = String.Empty;
        public string Password { get; set; } = String.Empty;

        public List<string> extFilters { get; set; } = new List<string>();


    }
}
