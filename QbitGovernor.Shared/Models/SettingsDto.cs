using System.ComponentModel.DataAnnotations;

namespace QbitGovernor.Shared.Models;

public sealed class GovernorSettings
{
    public List<SettingsDto> Instances { get; set; } = [];
}

public sealed class SettingsDto
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = "Local";
    public string ServerBaseEndPoint { get; set; } = "http://127.0.0.1:8080";
    public bool UseApiKey { get; set; }
    public string ApiKey { get; set; } = "";
    public bool HasApiKey { get; set; }
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
    public bool HasPassword { get; set; }
    public bool Enabled { get; set; }
    public bool FilterFiles { get; set; }
    [Range(0, int.MaxValue)]
    public int MinFileSizeFilter { get; set; }
    public List<string> ExtFilters { get; set; } = [];

    public static bool ValidApiKey(string? key) =>
        key is { Length: 32 } && key.StartsWith("qbt_", StringComparison.Ordinal) &&
        key.Skip(4).All(char.IsAsciiLetterOrDigit);

    public bool ValidEndpoint() =>
        Uri.TryCreate(ServerBaseEndPoint, UriKind.Absolute, out var uri) &&
        uri.Scheme is "http" or "https" && uri.UserInfo == "" &&
        uri.Query == "" && uri.Fragment == "" && uri.Port > 0;
}
