namespace QbitGovernor.Service.Models
{
    internal class Torrent
    {

        // Torrrent contains a list of files
        public required string Hash { get; init; }

        public List<File> Files { get; set; }

        public Torrent()
        {

        }

    }
}
