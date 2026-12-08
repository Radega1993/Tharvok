using System;
using UnityEngine;

namespace Umbral.Presentation.UI
{
    public sealed class CompanyGuildArt : ScriptableObject
    {
        public NamedSprite[] Entries = new NamedSprite[0];

        public Sprite Find(string name)
        {
            if (string.IsNullOrEmpty(name) || Entries == null)
                return null;
            for (int i = 0; i < Entries.Length; i++)
            {
                if (Entries[i].Name == name)
                    return Entries[i].Sprite;
            }

            return null;
        }

        public static CompanyGuildArt Load()
        {
            return Resources.Load<CompanyGuildArt>("Umbral/CompanyGuildArt");
        }
    }

    [Serializable]
    public struct NamedSprite
    {
        public string Name;
        public Sprite Sprite;
    }
}
