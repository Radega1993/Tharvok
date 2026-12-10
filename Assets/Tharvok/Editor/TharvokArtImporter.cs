using UnityEditor;
using UnityEngine;
using System.IO;

namespace Tharvok.EditorTools
{
    // Art-only import policy. Does not mutate gameplay, scenes, data or package settings.
    public sealed class TharvokArtImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            const string root = "Assets/Tharvok/Art/";
            if (!assetPath.StartsWith(root, System.StringComparison.Ordinal)) return;
            var importer = (TextureImporter)assetImporter;
            string relative = assetPath.Substring(root.Length);
            if (relative.StartsWith("Characters/", System.StringComparison.Ordinal)
                || relative.StartsWith("Items/", System.StringComparison.Ordinal))
            {
                ApplyCharacterOrItem(importer, relative.StartsWith("Characters/", System.StringComparison.Ordinal));
                return;
            }
            if (relative.StartsWith("Branding/V1_1/", System.StringComparison.Ordinal))
            {
                ApplyIdentity(importer, relative);
                return;
            }
            bool paintedMap = relative.StartsWith("Maps/V1_3/");
            bool map = relative.StartsWith("Maps/");
            bool ui = relative.StartsWith("UI/");
            bool unit = relative.StartsWith("Units/") || relative.StartsWith("Enemies/");
            bool terrain = relative.StartsWith("Terrain/");
            bool portrait = relative.StartsWith("Portraits/");
            bool fx = relative.StartsWith("FX/");
            bool brand = relative.StartsWith("Branding/");
            bool v1 = relative.StartsWith("V1/");
            string name = Path.GetFileNameWithoutExtension(relative);
            if (!(map || ui || unit || terrain || portrait || fx || brand || v1)) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = map || brand ? 2048 : portrait ? 1024 : 1024;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            if (ui || fx) importer.textureCompression = TextureImporterCompression.Uncompressed;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = paintedMap ? (int)SpriteAlignment.Center : (int)SpriteAlignment.Custom;
            bool v1Body = v1 && (relative.StartsWith("V1/Races/") || relative.StartsWith("V1/Enemies/")) && !name.EndsWith("_portrait");
            settings.spritePivot = unit || v1Body ? new Vector2(.5f,.21f) : new Vector2(.5f,.5f);
            if (unit)
            {
                // Static renders 384px, animation frames 256px; equal canvas world size.
                settings.spritePixelsPerUnit = relative.Contains("/Animations/") ? 171 : 256;
                if(relative.Contains("/Painted/")) settings.spritePixelsPerUnit = 256;
            }
            else if (v1Body) settings.spritePixelsPerUnit = 256;
            else if (v1 && relative.StartsWith("V1/Routes/")) settings.spritePixelsPerUnit = 80;
            else if (paintedMap) settings.spritePixelsPerUnit = 64;
            else if (map) settings.spritePixelsPerUnit = 80;
            else if (terrain) settings.spritePixelsPerUnit = 256;
            else settings.spritePixelsPerUnit = 100;
            if (ui && !name.StartsWith("icon_"))
                settings.spriteBorder = new Vector4(36,36,36,36);
            else settings.spriteBorder = Vector4.zero;
            importer.SetTextureSettings(settings);
            if (!paintedMap)
                return;
            importer.sRGBTexture = true;
            SetPaintedPlatform(importer, "DefaultTexturePlatform", false);
            SetPaintedPlatform(importer, "Standalone", true);
            SetPaintedMobile(importer, "Android");
            SetPaintedMobile(importer, "iPhone");
        }

        static void SetPaintedPlatform(TextureImporter importer, string name, bool overridden)
        {
            var platform = importer.GetPlatformTextureSettings(name);
            platform.name = name;
            platform.overridden = overridden;
            platform.maxTextureSize = 2048;
            platform.textureCompression = TextureImporterCompression.Compressed;
            platform.format = TextureImporterFormat.Automatic;
            importer.SetPlatformTextureSettings(platform);
        }

        static void SetPaintedMobile(TextureImporter importer, string name)
        {
            var platform = importer.GetPlatformTextureSettings(name);
            platform.name = name;
            platform.overridden = true;
            platform.maxTextureSize = 2048;
            platform.format = TextureImporterFormat.ASTC_6x6;
            platform.compressionQuality = 50;
            importer.SetPlatformTextureSettings(platform);
        }

        static void ApplyIdentity(TextureImporter importer, string relative)
        {
            string name = Path.GetFileNameWithoutExtension(relative);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.npotScale = TextureImporterNPOTScale.None;
            bool photo = relative.EndsWith(".jpg", System.StringComparison.OrdinalIgnoreCase);
            int size = name == "THARVOK_Logo" ? 4096 : 2048;
            importer.maxTextureSize = size;
            importer.textureCompression = photo
                ? TextureImporterCompression.CompressedHQ
                : TextureImporterCompression.Uncompressed;
            var standalone = importer.GetPlatformTextureSettings("Standalone");
            standalone.overridden = true;
            standalone.maxTextureSize = size;
            standalone.textureCompression = photo
                ? TextureImporterCompression.CompressedHQ
                : TextureImporterCompression.Uncompressed;
            standalone.format = photo ? TextureImporterFormat.Automatic : TextureImporterFormat.RGBA32;
            importer.SetPlatformTextureSettings(standalone);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spritePivot = new Vector2(0.5f, 0.5f);
            settings.spritePixelsPerUnit = 100;
            settings.spriteBorder = Vector4.zero;
            importer.SetTextureSettings(settings);
        }

        static void ApplyCharacterOrItem(TextureImporter importer, bool character)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 512;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = character ? new Vector2(0.5f, 54f / 384f) : new Vector2(0.5f, 0.5f);
            settings.spritePixelsPerUnit = character ? 256 : 100;
            settings.spriteBorder = Vector4.zero;
            importer.SetTextureSettings(settings);
        }

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Tharvok/Audio/")) return;
            var importer = (AudioImporter)assetImporter;
            bool music = assetPath.EndsWith("ambient_fortress.wav") || assetPath.Contains("/Audio/Music/");
            importer.forceToMono = !music;
            importer.loadInBackground = false;
            var s = importer.defaultSampleSettings;
            s.loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
            s.quality = .75f;
            s.preloadAudioData = true;
            importer.defaultSampleSettings = s;
        }
    }
}
