namespace Umbral.Application.Catalog
{
    public interface IContentSource
    {
        bool TryRead(string id, out string json, out string error);
    }

    public sealed class MemoryContentSource : IContentSource
    {
        readonly System.Collections.Generic.Dictionary<string, string> _files;

        public MemoryContentSource(System.Collections.Generic.Dictionary<string, string> files)
        {
            _files = files;
        }

        public bool TryRead(string id, out string json, out string error)
        {
            if (_files != null && _files.TryGetValue(id, out json))
            {
                error = null;
                return true;
            }

            json = null;
            error = "Missing content '" + id + "'.";
            return false;
        }
    }
}
