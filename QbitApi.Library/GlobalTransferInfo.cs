using System.ComponentModel;
using System.Data;
using System.Runtime.Serialization;
using System.Text.Json.Serialization;

namespace QbitApi.Library
{
    public class GlobalTransferInfo
    {
        [JsonPropertyName("dl_info_speed")]
        [Description("Global download rate (bytes/s)")]
        public long? DownloadInfoSpeed { get; set; }

        [JsonPropertyName("dl_info_data")]
        [Description("Data downloaded this session (bytes)")]
        public long? DownloadInfoData { get; set; }

        [JsonPropertyName("up_info_speed")]
        [Description("Global upload rate (bytes/s)")]
        public long? UploadInfoSpeed { get; set; }

        [JsonPropertyName("up_info_data")]
        [Description("Data uploaded this session (bytes)")]
        public long? UploadInfoData { get; set; }

        [JsonPropertyName("dl_rate_limit")]
        [Description("Download rate limit (bytes/s)")]
        public long? DownloadRateLimit { get; set; }

        [JsonPropertyName("up_rate_limit")]
        [Description("Upload rate limit (bytes/s)")]
        public long? UploadRateLimit { get; set; }

        [JsonPropertyName("dht_nodes")]
        [Description("DHT nodes connected to")]
        public int DhtNodes { get; set; }

        [JsonPropertyName("connection_status")]
        [Description("Connection status. See possible values in API documentation.")]
        public ConnectionStatus ConnectionStatus { get; set; }

        [JsonPropertyName("queueing")]
        [Description("True if torrent queueing is enabled")]
        public bool Queueing { get; set; }

        [JsonPropertyName("use_alt_speed_limits")]
        [Description("True if alternative speed limits are enabled")]
        public bool UseAltSpeedLimits { get; set; }

        [JsonPropertyName("refresh_interval")]
        [Description("Transfer list refresh interval (milliseconds)")]
        public int RefreshInterval { get; set; }



        /// <summary>
        /// Just incase unidentified data is also included
        /// </summary>
        [JsonExtensionData]
        public Dictionary<string, JsonElement>? ExtensionData { get; set; }
    }
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ConnectionStatus
    {
        [EnumMember(Value = "connected")]
        Connected,
        [EnumMember(Value = "firewalled")]
        Firewalled,
        [EnumMember(Value = "disconnected")]
        Disconnected
    }
}
