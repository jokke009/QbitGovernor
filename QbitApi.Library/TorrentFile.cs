using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace QbitApi.Library
{
    public class TorrentFile
    {
        [JsonPropertyName("index")]
        [Description("File index")]
        public int Index { get; set; }

        [JsonPropertyName("name")]
        [Description("File name (including relative path)")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("size")]
        [Description("File size (bytes)")]
        public long Size { get; set; }

        [JsonPropertyName("progress")]
        [Description("File progress (percentage/100)")]
        public float Progress { get; set; }

        [JsonPropertyName("priority")]
        [Description("File priority. See possible values in API documentation.")]
        public FilePriority Priority { get; set; }

        [JsonPropertyName("is_seed")]
        [Description("True if file is seeding/complete")]
        public bool IsSeed { get; set; }

        [JsonPropertyName("piece_range")]
        [Description("The first number is the starting piece index and the second number is the ending piece index (inclusive)")]
        public int[] PieceRange { get; set; } = [];

        [JsonPropertyName("availability")]
        [Description("Percentage of file pieces currently available (percentage/100)")]
        public float Availability { get; set; }

        // Additional properties...

        // Enum for Priority
        public enum FilePriority
        {
            [Description("Do not download")]
            DoNotDownload = 0,

            [Description("Normal priority")]
            NormalPriority = 1,

            [Description("High priority")]
            HighPriority = 6,

            [Description("Maximal priority")]
            MaximalPriority = 7
        }
    }
}
