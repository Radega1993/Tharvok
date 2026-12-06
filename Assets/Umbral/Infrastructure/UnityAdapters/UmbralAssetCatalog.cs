using System;
using System.Collections.Generic;
using UnityEngine;

namespace Umbral.Infrastructure.UnityAdapters
{
    [CreateAssetMenu(fileName = "UmbralAssetCatalog", menuName = "Umbral/Asset Catalog")]
    public sealed class UmbralAssetCatalog : ScriptableObject
    {
        public List<SpriteRef> Units = new List<SpriteRef>();
        public List<SpriteRef> Enemies = new List<SpriteRef>();
        public List<SpriteRef> Terrain = new List<SpriteRef>();
        public List<SpriteRef> Ui = new List<SpriteRef>();
        public List<SpriteRef> Fx = new List<SpriteRef>();
        public List<SpriteRef> Portraits = new List<SpriteRef>();
        public List<AudioRef> Audio = new List<AudioRef>();
        public List<SpriteRef> Bindings = new List<SpriteRef>();
        public Sprite Placeholder;

        public Sprite FindSprite(string group, string id)
        {
            var list = Group(group);
            if (list == null || string.IsNullOrEmpty(id))
                return null;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null && list[i].Id == id)
                    return list[i].Sprite;
            }

            return null;
        }

        public AudioClip FindAudio(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            for (int i = 0; i < Audio.Count; i++)
            {
                if (Audio[i] != null && Audio[i].Id == id)
                    return Audio[i].Clip;
            }

            return null;
        }

        List<SpriteRef> Group(string group)
        {
            switch (group)
            {
                case "units": return Units;
                case "enemies": return Enemies;
                case "terrain": return Terrain;
                case "ui": return Ui;
                case "fx": return Fx;
                case "portraits": return Portraits;
                case "v1": return Bindings;
                default: return null;
            }
        }
    }

    [Serializable]
    public sealed class SpriteRef
    {
        public string Id;
        public Sprite Sprite;
    }

    [Serializable]
    public sealed class AudioRef
    {
        public string Id;
        public AudioClip Clip;
    }
}
