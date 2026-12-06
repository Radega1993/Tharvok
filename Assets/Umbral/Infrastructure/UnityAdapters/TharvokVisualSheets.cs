using System.Collections.Generic;
using UnityEngine;

namespace Umbral.Infrastructure.UnityAdapters
{
    /// <summary>
    /// One loadable group of serialized sprites. A base, a rank or an item slot
    /// is its own asset so opening a recruit does not load every picture.
    /// </summary>
    public sealed class TharvokVisualSheet : ScriptableObject
    {
        public string GroupId;
        public List<SpriteRef> Sprites = new List<SpriteRef>();

        public Sprite Find(string id)
        {
            if (string.IsNullOrEmpty(id) || Sprites == null)
                return null;
            for (int i = 0; i < Sprites.Count; i++)
            {
                SpriteRef entry = Sprites[i];
                if (entry != null && entry.Id == id && entry.Sprite != null)
                    return entry.Sprite;
            }

            return null;
        }
    }
}
