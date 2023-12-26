using QbitApi.Library;
using System.Collections.Concurrent;

namespace QbitGovernor.Service.Models
{
    internal class Torrent
    {

        // Torrrent contains a list of files
        public string Hash { get; init; }
        internal ConcurrentDictionary<int, File> Files { get => _files; set => _files = value; }

        private ConcurrentDictionary<int, File> _files;

        public Torrent(string hash)
        {
            Hash = hash;
            Files = new ConcurrentDictionary<int, File>(); 
        }


        //ToDO / CONSIDER
        public Torrent(TorrentInfo info) 
        { 
        }

        // helper methods


        public List<int> GetSkipFileIds()
        {
            // var list = this.Files.Select(x => x.Key)
            var list = this.Files.Values.Where(f => f.Skip).Select(x => x.Id).ToList();

            return list;
        }

    }
}
