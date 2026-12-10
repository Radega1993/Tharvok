using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using Umbral.Infrastructure.UnityAdapters;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.U2D;

namespace Umbral.EditorTools
{
    public static class UmbralArtCatalog
    {
        const string CatalogPath = "Assets/Umbral/Resources/Umbral/UmbralAssetCatalog.asset";

        [MenuItem("Umbral/Art/Rebuild Catalog")]
        public static void Rebuild()
        {
            AssetDatabase.ImportAsset("Assets/Tharvok", ImportAssetOptions.ImportRecursive);
            EnsureFont("Assets/Tharvok/Art/Fonts/NotoSans-Regular.ttf", "NotoSans");
            EnsureFont("Assets/Tharvok/Art/Fonts/NotoSerifDisplay-Bold.ttf", "NotoSerif");

            var catalog = AssetDatabase.LoadAssetAtPath<UmbralAssetCatalog>(CatalogPath);
            if (catalog == null)
                throw new InvalidOperationException("Asset catalog is missing at " + CatalogPath);

            catalog.Units = Load("Assets/Umbral/Art/Units");
            PutFolder(catalog.Units, "Assets/Tharvok/Art/Units/Painted", false, null);
            catalog.Enemies = Load("Assets/Umbral/Art/Enemies");
            PutFolder(catalog.Enemies, "Assets/Tharvok/Art/Enemies/Painted", false, null);
            PutFolder(catalog.Enemies, "Assets/Tharvok/Art/Enemies/Painted/V1_1", false, null);
            catalog.Terrain = Load("Assets/Umbral/Art/Terrain");
            PutFolder(catalog.Terrain, "Assets/Tharvok/Art/Terrain", false, null);
            PutFolder(catalog.Terrain, "Assets/Tharvok/Art/Terrain/Painted", false, null);
            catalog.Ui = Load("Assets/Umbral/Art/UI");
            PutFolder(catalog.Ui, "Assets/Tharvok/Art/UI", false, null);
            PutFolder(catalog.Ui, "Assets/Tharvok/Art/UI/V1_1", false, null);
            PutFolder(catalog.Ui, "Assets/Tharvok/Art/Branding", false, null);
            PutFolder(catalog.Ui, "Assets/Tharvok/Art/Branding/V1_1", false, null);
            ConfigurePaintedMaps();
            PutFolder(catalog.Ui, "Assets/Tharvok/Art/Maps", false, MapId);
            PutFolder(catalog.Ui, "Assets/Tharvok/Art/Maps/V1_3", false, MapId);
            catalog.Fx = Load("Assets/Umbral/Art/FX");
            PutFolder(catalog.Fx, "Assets/Tharvok/Art/FX", true, FxId);
            PutFolder(catalog.Fx, "Assets/Tharvok/Art/FX/V1_1", false, null);
            catalog.Portraits = Load("Assets/Umbral/Art/Portraits");
            PutFolder(catalog.Portraits, "Assets/Tharvok/Art/Portraits", false, null);
            catalog.Bindings = new List<SpriteRef>();
            PutPrefixed(catalog.Bindings, "Assets/Tharvok/Art/V1/Races", "race");
            PutPrefixed(catalog.Bindings, "Assets/Tharvok/Art/V1/Classes", "class");
            PutPrefixed(catalog.Bindings, "Assets/Tharvok/Art/V1/Items", "item");
            PutPrefixed(catalog.Bindings, "Assets/Tharvok/Art/V1/Enemies", "enemy");
            PutPrefixed(catalog.Bindings, "Assets/Tharvok/Art/V1/Routes", "route");
            PutPrefixed(catalog.Bindings, "Assets/Tharvok/Art/V1/Ui", "ui");
            catalog.Audio = LoadAudio("Assets/Umbral/Audio");
            PutAudio(catalog.Audio, "Assets/Tharvok/Audio");
            PutAudio(catalog.Audio, "Assets/Tharvok/Audio/V1_1");
            PutAudio(catalog.Audio, "Assets/Tharvok/Audio/Music", "*.mp3");
            PutAudio(catalog.Audio, "Assets/Tharvok/Audio/Music", "*.ogg");
            EditorUtility.SetDirty(catalog);
            EnsureAtlas("Assets/Tharvok/Art/Units/Painted/PaintedUnits.spriteatlas", "Assets/Tharvok/Art/Units/Painted");
            EnsureAtlas("Assets/Tharvok/Art/Enemies/Painted/PaintedEnemies.spriteatlas", "Assets/Tharvok/Art/Enemies/Painted");
            EnsureAtlas("Assets/Tharvok/Art/Enemies/Painted/V1_1/BestiaryV1_1.spriteatlas", "Assets/Tharvok/Art/Enemies/Painted/V1_1");
            EnsureAtlas("Assets/Tharvok/Art/UI/Ui.spriteatlas", "Assets/Tharvok/Art/UI");
            EnsureAtlas("Assets/Tharvok/Art/Terrain/Painted/PaintedTerrain.spriteatlas", "Assets/Tharvok/Art/Terrain/Painted");
            AssetDatabase.SaveAssets();
            Debug.Log("[Umbral] Art catalog rebuilt. v1=" + catalog.Bindings.Count
                + " units=" + catalog.Units.Count
                + " enemies=" + catalog.Enemies.Count
                + " terrain=" + catalog.Terrain.Count
                + " ui=" + catalog.Ui.Count
                + " fx=" + catalog.Fx.Count
                + " portraits=" + catalog.Portraits.Count
                + " audio=" + catalog.Audio.Count);
        }

        [MenuItem("Umbral/Art/Bind Maps")]
        public static void BindMaps()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<UmbralAssetCatalog>(CatalogPath);
            if (catalog == null)
                throw new InvalidOperationException("Asset catalog is missing at " + CatalogPath);
            ConfigurePaintedMaps();
            PutFolder(catalog.Ui, "Assets/Tharvok/Art/Maps", false, MapId);
            PutFolder(catalog.Ui, "Assets/Tharvok/Art/Maps/V1_3", false, MapId);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log("[THARVOK] Route maps bound. ui=" + catalog.Ui.Count);
        }

        static void ConfigurePaintedMaps()
        {
            string[] files =
            {
                "Assets/Tharvok/Art/Maps/V1_3/pass.png",
                "Assets/Tharvok/Art/Maps/V1_3/forest.png",
                "Assets/Tharvok/Art/Maps/V1_3/ridge.png"
            };
            for (int i = 0; i < files.Length; i++)
            {
                var importer = AssetImporter.GetAtPath(files[i]) as TextureImporter;
                if (importer == null)
                    continue;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.sRGBTexture = true;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.spritePixelsPerUnit = 64f;
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteAlignment = (int)SpriteAlignment.Center;
                settings.spritePivot = new Vector2(0.5f, 0.5f);
                settings.spritePixelsPerUnit = 64f;
                settings.alphaIsTransparency = true;
                settings.readable = false;
                importer.SetTextureSettings(settings);
                SetMapPlatform(importer, "DefaultTexturePlatform", TextureImporterCompression.Compressed);
                SetMapPlatform(importer, "Standalone", TextureImporterCompression.Compressed);
                SetMobile(importer, "Android");
                SetMobile(importer, "iPhone");
                importer.SaveAndReimport();
            }
        }

        static void SetMapPlatform(TextureImporter importer, string name, TextureImporterCompression compression)
        {
            var platform = importer.GetPlatformTextureSettings(name);
            platform.name = name;
            platform.overridden = name != "DefaultTexturePlatform";
            platform.maxTextureSize = 2048;
            platform.textureCompression = compression;
            platform.format = TextureImporterFormat.Automatic;
            importer.SetPlatformTextureSettings(platform);
        }

        static void SetMobile(TextureImporter importer, string name)
        {
            var platform = importer.GetPlatformTextureSettings(name);
            platform.name = name;
            platform.overridden = true;
            platform.maxTextureSize = 2048;
            platform.format = TextureImporterFormat.ASTC_6x6;
            platform.compressionQuality = 50;
            importer.SetPlatformTextureSettings(platform);
        }

        static string MapId(string assetPath)
        {
            return "map_" + Path.GetFileNameWithoutExtension(assetPath);
        }

        public static void BindBranding()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<UmbralAssetCatalog>(CatalogPath);
            if (catalog == null)
                throw new InvalidOperationException("Asset catalog is missing at " + CatalogPath);
            PutFolder(catalog.Ui, "Assets/Tharvok/Art/Branding/V1_1", false, null);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log("[THARVOK] Branding bound into the UI catalog. ui=" + catalog.Ui.Count);
        }

        static List<SpriteRef> Load(string folder)
        {
            var list = new List<SpriteRef>();
            PutFolder(list, folder, false, null);
            return list;
        }

        static void PutFolder(List<SpriteRef> list, string assetFolder, bool nested, Func<string, string> idOf)
        {
            string root = Abs(assetFolder);
            if (!Directory.Exists(root))
                return;
            string[] files = Directory.GetFiles(root, "*.*", nested ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly);
            Array.Sort(files, StringComparer.Ordinal);
            for (int i = 0; i < files.Length; i++)
            {
                string assetPath = ToAsset(files[i]);
                if (assetPath.Contains("/Animations/") || assetPath.IndexOf("_sheet.", StringComparison.OrdinalIgnoreCase) >= 0)
                    continue;
                if (!assetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                    && !assetPath.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase))
                    continue;
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                if (sprite == null)
                    continue;
                string id = idOf != null ? idOf(assetPath) : Path.GetFileNameWithoutExtension(assetPath);
                Put(list, id, sprite);
            }
        }

        static string FxId(string assetPath)
        {
            int mark = assetPath.IndexOf("/FX/", StringComparison.Ordinal);
            string rest = mark >= 0 ? assetPath.Substring(mark + 4) : Path.GetFileName(assetPath);
            string folder = Path.GetDirectoryName(rest)?.Replace('\\', '/');
            string name = Path.GetFileNameWithoutExtension(rest);
            if (string.IsNullOrEmpty(folder))
                return name;
            return folder + "_" + name;
        }

        static void PutPrefixed(List<SpriteRef> list, string assetFolder, string prefix)
        {
            PutFolder(list, assetFolder, false, path => prefix + "/" + Path.GetFileNameWithoutExtension(path));
        }

        static void Put(List<SpriteRef> list, string id, Sprite sprite)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null && list[i].Id == id)
                {
                    list[i].Sprite = sprite;
                    return;
                }
            }

            list.Add(new SpriteRef { Id = id, Sprite = sprite });
        }

        static List<AudioRef> LoadAudio(string folder)
        {
            var list = new List<AudioRef>();
            PutAudio(list, folder);
            return list;
        }

        static void PutAudio(List<AudioRef> list, string assetFolder)
        {
            PutAudio(list, assetFolder, "*.wav");
        }

        static void PutAudio(List<AudioRef> list, string assetFolder, string pattern)
        {
            string root = Abs(assetFolder);
            if (!Directory.Exists(root))
                return;
            string[] files = Directory.GetFiles(root, pattern, SearchOption.TopDirectoryOnly);
            Array.Sort(files, StringComparer.Ordinal);
            for (int i = 0; i < files.Length; i++)
            {
                string assetPath = ToAsset(files[i]);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
                if (clip == null)
                    continue;
                string id = Path.GetFileNameWithoutExtension(assetPath);
                for (int n = 0; n < list.Count; n++)
                {
                    if (list[n] != null && list[n].Id == id)
                    {
                        list[n].Clip = clip;
                        clip = null;
                        break;
                    }
                }

                if (clip != null)
                    list.Add(new AudioRef { Id = id, Clip = clip });
            }
        }

        static void EnsureFont(string ttfPath, string assetName)
        {
            string dest = "Assets/Umbral/Resources/Umbral/" + assetName + ".asset";
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(dest) != null)
                return;
            var importer = AssetImporter.GetAtPath(ttfPath) as TrueTypeFontImporter;
            if (importer != null)
            {
                importer.includeFontData = true;
                importer.SaveAndReimport();
            }

            var font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (font == null)
                throw new InvalidOperationException("Font missing: " + ttfPath);
            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(font, 48, 5, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            if (asset == null)
                throw new InvalidOperationException("Could not create " + assetName);
            AssetDatabase.CreateAsset(asset, dest);
            if (asset.material != null)
                AssetDatabase.AddObjectToAsset(asset.material, asset);
            Texture2D[] atlases = asset.atlasTextures;
            if (atlases != null)
            {
                for (int i = 0; i < atlases.Length; i++)
                {
                    if (atlases[i] != null)
                        AssetDatabase.AddObjectToAsset(atlases[i], asset);
                }
            }

            EditorUtility.SetDirty(asset);
        }

        static void EnsureAtlas(string assetPath, string folder)
        {
            if (AssetDatabase.LoadAssetAtPath<SpriteAtlas>(assetPath) != null)
                return;
            var atlas = new SpriteAtlas();
            atlas.SetIncludeInBuild(true);
            atlas.SetPackingSettings(new SpriteAtlasPackingSettings
            {
                enableRotation = false,
                enableTightPacking = false,
                padding = 4,
                blockOffset = 1
            });
            atlas.SetTextureSettings(new SpriteAtlasTextureSettings
            {
                readable = false,
                generateMipMaps = false,
                sRGB = true,
                filterMode = FilterMode.Bilinear
            });
            var platform = atlas.GetPlatformSettings("DefaultTexturePlatform");
            platform.maxTextureSize = 4096;
            platform.textureCompression = TextureImporterCompression.CompressedHQ;
            atlas.SetPlatformSettings(platform);
            AssetDatabase.CreateAsset(atlas, assetPath);
            var packable = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(folder);
            if (packable != null)
                atlas.Add(new[] { packable });
            EditorUtility.SetDirty(atlas);
        }

        static string Abs(string assetFolder)
        {
            return Path.Combine(Directory.GetParent(UnityEngine.Application.dataPath).FullName, assetFolder);
        }

        static string ToAsset(string file)
        {
            return file.Replace('\\', '/').Substring(file.Replace('\\', '/').IndexOf("Assets/", StringComparison.Ordinal));
        }
    }

    public sealed class V1ArtWatcher : AssetPostprocessor
    {
        const string Root = "Assets/Tharvok/Art/V1/";
        static bool _busy;

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (_busy)
                return;
            bool relevant = Touches(imported) || Touches(moved);
            if (!relevant)
                return;
            var catalog = AssetDatabase.LoadAssetAtPath<UmbralAssetCatalog>("Assets/Umbral/Resources/Umbral/UmbralAssetCatalog.asset");
            if (catalog == null)
                return;
            if (catalog.Bindings == null)
                catalog.Bindings = new List<SpriteRef>();
            _busy = true;
            try
            {
                Adopt(catalog, imported);
                Adopt(catalog, moved);
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();
            }
            finally
            {
                _busy = false;
            }
        }

        static bool Touches(string[] paths)
        {
            if (paths == null)
                return false;
            for (int i = 0; i < paths.Length; i++)
            {
                if (paths[i] != null && paths[i].StartsWith(Root, StringComparison.Ordinal))
                    return true;
            }

            return false;
        }

        static void Adopt(UmbralAssetCatalog catalog, string[] paths)
        {
            if (paths == null)
                return;
            for (int i = 0; i < paths.Length; i++)
            {
                string path = paths[i];
                if (string.IsNullOrEmpty(path) || !path.StartsWith(Root, StringComparison.Ordinal))
                    continue;
                if (!path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) && !path.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase))
                    continue;
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null)
                    continue;
                string id = BindingId(path);
                for (int n = 0; n < catalog.Bindings.Count; n++)
                {
                    if (catalog.Bindings[n] != null && catalog.Bindings[n].Id == id)
                    {
                        catalog.Bindings[n].Sprite = sprite;
                        sprite = null;
                        break;
                    }
                }

                if (sprite != null)
                    catalog.Bindings.Add(new SpriteRef { Id = id, Sprite = sprite });
            }
        }

        static string BindingId(string path)
        {
            string rest = path.Substring(Root.Length);
            string folder = Path.GetDirectoryName(rest)?.Replace('\\', '/');
            string name = Path.GetFileNameWithoutExtension(rest);
            if (folder == "Races")
                return "race/" + name;
            if (folder == "Classes")
                return "class/" + name;
            if (folder == "Items")
                return "item/" + name;
            if (folder == "Enemies")
                return "enemy/" + name;
            if (folder == "Routes")
                return "route/" + name;
            return "ui/" + name;
        }
    }
}
