using System.IO;

namespace Umbral.Application.Catalog
{
    public sealed class FileContentSource : IContentSource
    {
        readonly string _directory;

        public FileContentSource(string directory)
        {
            _directory = directory;
        }

        public bool TryRead(string id, out string json, out string error)
        {
            string path = Path.Combine(_directory, id + ".json");
            if (!File.Exists(path))
            {
                json = null;
                error = "Missing file " + path + ".";
                return false;
            }

            json = File.ReadAllText(path);
            error = null;
            return true;
        }
    }
}
