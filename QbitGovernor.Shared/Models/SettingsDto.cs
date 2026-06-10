using System.ComponentModel.DataAnnotations;

namespace QbitGovernor.Shared.Models;

/// <summary>
/// Settings exchanged between the Blazor client and the QbitGovernor service.
/// Mirrors the shape of <c>AppSettings</c> but is the wire-level contract.
/// </summary>
public class SettingsDto
{
    public string Title { get; set; } = string.Empty;

    [Required]
    [Url]
    public string ServerBaseEndPoint { get; set; } = "http://127.0.0.1:8080";

    [Required]
    public string Username { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;

    [Range(0, int.MaxValue)]
    public int MinFileSizeFilter { get; set; }

    public List<string> ExtFilters { get; set; } = new();
}
