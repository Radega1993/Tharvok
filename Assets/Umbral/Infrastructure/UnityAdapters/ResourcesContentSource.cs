using Umbral.Application.Catalog;
using UnityEngine;

namespace Umbral.Infrastructure.UnityAdapters
{
    public sealed class ResourcesContentSource : IContentSource
    {
        public const string ResourcePrefix = "Umbral/Data/";

        public bool TryRead(string id, out string json, out string error)
        {
            var asset = Resources.Load<TextAsset>(ResourcePrefix + id);
            if (asset == null)
            {
                json = null;
                error = "Resources text '" + ResourcePrefix + id + "' was not found.";
                return false;
            }

            json = asset.text;
            error = null;
            return true;
        }
    }
}
