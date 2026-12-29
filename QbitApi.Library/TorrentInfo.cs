using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace QbitApi.Library
{
    public class TorrentInfo
    {
        [JsonPropertyName("added_on")]
        [Description("Time (Unix Epoch) when the torrent was added to the client")]
        public long AddedOn { get; set; }

        [JsonPropertyName("amount_left")]
        [Description("Amount of data left to download (bytes)")]
        public long AmountLeft { get; set; }

        [JsonPropertyName("auto_tmm")]
        [Description("Whether this torrent is managed by Automatic Torrent Management")]
        public bool AutoTMM { get; set; }

        [JsonPropertyName("availability")]
        [Description("Percentage of file pieces currently available")]
        public float Availability { get; set; }

        [JsonPropertyName("category")]
        [Description("Category of the torrent")]
        public string Category { get; set; } = string.Empty;

        [JsonPropertyName("completed")]
        [Description("Amount of transfer data completed (bytes)")]
        public long Completed { get; set; }

        [JsonPropertyName("completion_on")]
        [Description("Time (Unix Epoch) when the torrent completed")]
        public long CompletionOn { get; set; }

        [JsonPropertyName("content_path")]
        [Description("Absolute path of torrent content (root path for multifile torrents, absolute file path for singlefile torrents)")]
        public string ContentPath { get; set; } = string.Empty;

        [JsonPropertyName("dl_limit")]
        [Description("Torrent download speed limit (bytes/s). -1 if unlimited.")]
        public int DownloadLimit { get; set; }

        [JsonPropertyName("dlspeed")]
        [Description("Torrent download speed (bytes/s)")]
        public long DownloadSpeed { get; set; }

        [JsonPropertyName("downloaded")]
        [Description("Amount of data downloaded")]
        public long Downloaded { get; set; }

        [JsonPropertyName("downloaded_session")]
        [Description("Amount of data downloaded this session")]
        public long DownloadedSession { get; set; }

        [JsonPropertyName("eta")]
        [Description("Torrent ETA (seconds)")]
        public long ETA { get; set; }

        [JsonPropertyName("f_l_piece_prio")]
        [Description("True if first last piece are prioritized")]
        public bool FirstLastPiecePriority { get; set; }

        [JsonPropertyName("force_start")]
        [Description("True if force start is enabled for this torrent")]
        public bool ForceStart { get; set; }

        [JsonPropertyName("hash")]
        [Description("Torrent hash")]
        public string Hash { get; set; } = string.Empty;

        [JsonPropertyName("last_activity")]
        [Description("Last time (Unix Epoch) when a chunk was downloaded/uploaded")]
        public long LastActivity { get; set; }

        [JsonPropertyName("magnet_uri")]
        [Description("Magnet URI corresponding to this torrent")]
        public string MagnetUri { get; set; } = string.Empty;

        [JsonPropertyName("max_ratio")]
        [Description("Maximum share ratio until torrent is stopped from seeding/uploading")]
        public float MaxRatio { get; set; }

        [JsonPropertyName("max_seeding_time")]
        [Description("Maximum seeding time (seconds) until torrent is stopped from seeding")]
        public int MaxSeedingTime { get; set; }

        [JsonPropertyName("name")]
        [Description("Torrent name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("num_complete")]
        [Description("Number of seeds in the swarm")]
        public int NumComplete { get; set; }

        [JsonPropertyName("num_incomplete")]
        [Description("Number of leechers in the swarm")]
        public int NumIncomplete { get; set; }

        [JsonPropertyName("num_leechs")]
        [Description("Number of leechers connected to")]
        public int NumLeechs { get; set; }

        [JsonPropertyName("num_seeds")]
        [Description("Number of seeds connected to")]
        public int NumSeeds { get; set; }

        [JsonPropertyName("priority")]
        [Description("Torrent priority. Returns -1 if queuing is disabled or torrent is in seed mode")]
        public int Priority { get; set; }

        [JsonPropertyName("progress")]
        [Description("Torrent progress (percentage/100)")]
        public float Progress { get; set; }

        [JsonPropertyName("ratio")]
        [Description("Torrent share ratio. Max ratio value: 9999.")]
        public float Ratio { get; set; }

        [JsonPropertyName("ratio_limit")]
        [Description("TODO (what is different from max_ratio?)")]
        public float RatioLimit { get; set; }

        [JsonPropertyName("save_path")]
        [Description("Path where this torrent's data is stored")]
        public string SavePath { get; set; } = string.Empty;

        [JsonPropertyName("seeding_time")]
        [Description("Torrent elapsed time while complete (seconds)")]
        public int SeedingTime { get; set; }

        [JsonPropertyName("seeding_time_limit")]
        [Description("TODO (what is different from max_seeding_time?) seeding_time_limit is a per-torrent setting...")]
        public int SeedingTimeLimit { get; set; }

        [JsonPropertyName("seen_complete")]
        [Description("Time (Unix Epoch) when this torrent was last seen complete")]
        public long SeenComplete { get; set; }

        [JsonPropertyName("seq_dl")]
        [Description("True if sequential download is enabled")]
        public bool SequentialDownload { get; set; }

        [JsonPropertyName("size")]
        [Description("Total size (bytes) of files selected for download")]
        public long Size { get; set; }

        [JsonPropertyName("state")]
        [Description("Torrent state. See table here below for the possible values")]
        public TorrentState State { get; set; }

        [JsonPropertyName("super_seeding")]
        [Description("True if super seeding is enabled")]
        public bool SuperSeeding { get; set; }

        [JsonPropertyName("tags")]
        [Description("Comma-concatenated tag list of the torrent")]
        public string Tags { get; set; } = string.Empty;

        [JsonPropertyName("time_active")]
        [Description("Total active time (seconds)")]
        public int TimeActive { get; set; }

        [JsonPropertyName("total_size")]
        [Description("Total size (bytes) of all files in this torrent (including unselected ones)")]
        public long TotalSize { get; set; }

        [JsonPropertyName("tracker")]
        [Description("The first tracker with working status. Returns empty string if no tracker is working.")]
        public string Tracker { get; set; } = string.Empty;

        [JsonPropertyName("up_limit")]
        [Description("Torrent upload speed limit (bytes/s). -1 if unlimited.")]
        public int UploadLimit { get; set; }

        [JsonPropertyName("uploaded")]
        [Description("Amount of data uploaded")]
        public long Uploaded { get; set; }

        [JsonPropertyName("uploaded_session")]
        [Description("Amount of data uploaded this session")]
        public long UploadedSession { get; set; }

        [JsonPropertyName("upspeed")]
        [Description("Torrent upload speed (bytes/s)")]
        public long UploadSpeed { get; set; }

        // Additional properties...

        // Enum for TorrentState
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public enum TorrentState
        {
            [EnumMember(Value = "error")]
            [Description("Some error occurred, applies to paused torrents")]
            Error,

            [EnumMember(Value = "missingFiles")]
            [Description("Torrent data files are missing")]
            MissingFiles,

            [EnumMember(Value = "uploading")]
            [Description("Torrent is being seeded and data is being transferred")]
            Uploading,

            [EnumMember(Value = "pausedUP")]
            [Description("Torrent is paused and has finished downloading")]
            PausedUp,

            [EnumMember(Value = "queuedUP")]
            [Description("Queuing is enabled and torrent is queued for upload")]
            QueuedUp,

            [EnumMember(Value = "stalledUP")]
            [Description("Torrent is being seeded, but no connections were made")]
            StalledUp,

            [EnumMember(Value = "checkingUP")]
            [Description("Torrent has finished downloading and is being checked")]
            CheckingUp,

            [EnumMember(Value = "forcedUP")]
            [Description("Torrent is forced to uploading and ignores queue limit")]
            ForcedUp,

            [EnumMember(Value = "allocating")]
            [Description("Torrent is allocating disk space for download")]
            Allocating,

            [EnumMember(Value = "downloading")]
            [Description("Torrent is being downloaded and data is being transferred")]
            Downloading,

            [EnumMember(Value = "metaDL")]
            [Description("Torrent has just started downloading and is fetching metadata")]
            MetaDL,

            [EnumMember(Value = "pausedDL")]
            [Description("Torrent is paused and has not finished downloading")]
            PausedDL,

            [EnumMember(Value = "queuedDL")]
            [Description("Queuing is enabled and torrent is queued for download")]
            QueuedDL,

            [EnumMember(Value = "stalledDL")]
            [Description("Torrent is being downloaded, but no connections were made")]
            StalledDL,

            [EnumMember(Value = "checkingDL")]
            [Description("Same as checkingUp, but torrent has not finished downloading")]
            CheckingDL,

            [EnumMember(Value = "forcedDL")]
            [Description("Torrent is forced to downloading to ignore queue limit")]
            ForcedDL,

            [EnumMember(Value = "checkingResumeData")]
            [Description("Checking resume data on qBt startup")]
            CheckingResumeData,

            [EnumMember(Value = "moving")]
            [Description("Torrent is moving to another location")]
            Moving,

            [EnumMember(Value = "unknown")]
            [Description("Unknown status")]
            Unknown,
            StoppedUP,
            StoppedDL,
            ForcedMetaDL
        }
    }
}
