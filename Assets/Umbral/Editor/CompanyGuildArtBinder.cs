using System.Collections.Generic;
using System.IO;
using Umbral.Presentation.UI;
using UnityEditor;
using UnityEngine;

namespace Umbral.EditorTools
{
    public sealed class CompanyGuildArtPostprocessor : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (assetPath == null || assetPath.IndexOf("CompanyGuildV1", System.StringComparison.Ordinal) < 0)
                return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.sRGBTexture = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteGenerateFallbackPhysicsShape = false;
            importer.SetTextureSettings(settings);
        }
    }

    public static class CompanyGuildArtBinder
    {
        const string Folder = "Assets/Tharvok/Art/UI/CompanyGuildV1";
        const string AssetPath = "Assets/Umbral/Resources/Umbral/CompanyGuildArt.asset";

        [MenuItem("Umbral/Art/Bind Company Guild")]
        public static void Bind()
        {
            var art = AssetDatabase.LoadAssetAtPath<CompanyGuildArt>(AssetPath);
            if (art == null)
            {
                art = ScriptableObject.CreateInstance<CompanyGuildArt>();
                Directory.CreateDirectory(Path.GetDirectoryName(AssetPath));
                AssetDatabase.CreateAsset(art, AssetPath);
            }

            string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { Folder });
            var entries = new List<NamedSprite>();
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null)
                    continue;
                entries.Add(new NamedSprite { Name = Path.GetFileNameWithoutExtension(path), Sprite = sprite });
            }

            entries.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
            art.Entries = entries.ToArray();
            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssetIfDirty(art);
            Debug.Log("[Umbral] Company guild art bound: " + entries.Count);
        }
    }
}
