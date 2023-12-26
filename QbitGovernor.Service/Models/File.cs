namespace QbitGovernor.Service.Models
{
    internal class File
    {
        public int Id { get; init; }
        public string Name { get; init; }
        public string Extension { get; private set; }
        public long Size { get; init; }

        public bool Skip { get; set; }

        //mininmal decoupled constructor
        public File(int id, string name, long size, bool skipped)
        {
            Id = id;
            Name = name;
            Size = size;
            Skip = skipped;

            Extension = GetFileExtension(name);

        }

        private string GetFileExtension(string fileName)
        {
            int lastDotIndex = fileName.LastIndexOf('.');

            // Check if a dot is found and it's not the last character
            if (lastDotIndex >= 0 && lastDotIndex < fileName.Length - 1)
            {
                return fileName.Substring(lastDotIndex + 1);
            }

            // No extension found
            return string.Empty;
        }



    }
}
