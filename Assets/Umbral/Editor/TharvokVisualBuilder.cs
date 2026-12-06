using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Umbral.Application.Catalog;
using Umbral.Application.Content;
using Umbral.Infrastructure.UnityAdapters;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace Umbral.EditorTools
{
    public static class TharvokVisualBuilder
    {
        const string ManifestPath = "Assets/Umbral/Editor/TharvokVisualManifest.json";
        const string OutDir = "Assets/Umbral/Resources/Umbral/Visual";
        const string ReportPath = "Docs/QA/V1Art/visual_report.txt";

        [MenuItem("Umbral/Art/Build V1 Visuals")]
        public static void Build()
        {
            if (!File.Exists(ManifestPath))
                throw new InvalidOperationException("Missing " + ManifestPath);

            JsonNode root = JsonParser.Parse(File.ReadAllText(ManifestPath));
            Directory.CreateDirectory(OutDir);
            var report = new StringBuilder();
            int resolved = 0;
            int missing = 0;
            int nullSprites = 0;
            var paths = new HashSet<string>();
            var duplicatePaths = new List<string>();
            var unknown = new List<string>();
            var expected = new HashSet<string>();

            var groups = new Dictionary<string, List<SpriteRef>>();
            JsonNode characters = root.Get("characters");
            if (characters == null || characters.Array == null)
                throw new InvalidOperationException("manifest characters");
            for (int i = 0; i < characters.Array.Count; i++)
            {
                JsonNode row = characters.Array[i];
                string race = Text(row, "raceId");
                string variant = Text(row, "variantId");
                int rank = (int)Num(row, "rank");
                string path = Text(row, "path");
                string group = race + (rank <= 0 ? "_base" : rank == 1 ? "_rank1" : "_rank2");
                NotePath(path, paths, duplicatePaths, expected);
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null)
                {
                    missing++;
                    unknown.Add(race + ":" + variant + " " + path);
                    continue;
                }

                resolved++;
                Add(groups, group, variant, sprite);
            }

            const string dataRoot = "Assets/Umbral/Resources/Umbral/Data";
            if (!V1Content.TryParse(
                    File.ReadAllText(dataRoot + "/v1_races.json"),
                    File.ReadAllText(dataRoot + "/v1_classes.json"),
                    File.ReadAllText(dataRoot + "/v1_items.json"),
                    File.ReadAllText(dataRoot + "/v1_economy.json"),
                    out string contentError))
                throw new InvalidOperationException(contentError);

            JsonNode items = root.Get("items");
            if (items == null || items.Array == null)
                throw new InvalidOperationException("manifest items");
            for (int i = 0; i < items.Array.Count; i++)
            {
                JsonNode row = items.Array[i];
                string id = Text(row, "id");
                string path = Text(row, "path");
                NotePath(path, paths, duplicatePaths, expected);
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null)
                {
                    missing++;
                    unknown.Add(id + " " + path);
                    continue;
                }

                resolved++;
                Add(groups, ItemGroup(id), id, sprite);
            }

            var onDisk = new List<string>();
            CollectPng("Assets/Tharvok/Art/Characters", onDisk);
            CollectPng("Assets/Tharvok/Art/Items", onDisk);
            var extra = new List<string>();
            for (int i = 0; i < onDisk.Count; i++)
            {
                if (!expected.Contains(onDisk[i]))
                    extra.Add(onDisk[i]);
            }

            foreach (KeyValuePair<string, List<SpriteRef>> pair in groups)
            {
                for (int i = 0; i < pair.Value.Count; i++)
                {
                    if (pair.Value[i].Sprite == null)
                        nullSprites++;
                }

                string assetPath = OutDir + "/" + pair.Key + ".asset";
                var sheet = AssetDatabase.LoadAssetAtPath<TharvokVisualSheet>(assetPath);
                if (sheet == null)
                {
                    sheet = ScriptableObject.CreateInstance<TharvokVisualSheet>();
                    AssetDatabase.CreateAsset(sheet, assetPath);
                }

                sheet.GroupId = pair.Key;
                sheet.Sprites = pair.Value;
                EditorUtility.SetDirty(sheet);
            }

            BuildAtlases(groups);
            AssetDatabase.SaveAssets();

            report.AppendLine("THARVOK visual catalog");
            report.AppendLine("resolved=" + resolved);
            report.AppendLine("missing=" + missing);
            report.AppendLine("nullSprites=" + nullSprites);
            report.AppendLine("duplicatePaths=" + duplicatePaths.Count);
            report.AppendLine("extraFiles=" + extra.Count);
            report.AppendLine("groups=" + groups.Count);
            report.AppendLine("charactersExpected=370 itemsExpected=100");
            for (int i = 0; i < duplicatePaths.Count; i++)
                report.AppendLine("duplicate " + duplicatePaths[i]);
            for (int i = 0; i < unknown.Count; i++)
                report.AppendLine("missing " + unknown[i]);
            for (int i = 0; i < extra.Count; i++)
                report.AppendLine("extra " + extra[i]);
            long bytes = 0;
            for (int i = 0; i < onDisk.Count; i++)
            {
                string abs = Path.Combine(Directory.GetParent(UnityEngine.Application.dataPath).FullName, onDisk[i]);
                if (File.Exists(abs))
                    bytes += new FileInfo(abs).Length;
            }

            report.AppendLine("pngFiles=" + onDisk.Count);
            report.AppendLine("pngBytes=" + bytes);
            report.AppendLine("loadUnit=one base, one rank or one item slot. A race atlas is split so the base page does not include rank 1 and rank 2.");
            report.AppendLine("itemSlots=v1_items.json. I003 is accessory, so it is not packed with I001-I062.");
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath) ?? "Docs/QA/V1Art");
            File.WriteAllText(ReportPath, report.ToString());
            Debug.Log("[Umbral] V1 visuals. resolved=" + resolved + " missing=" + missing + " extra=" + extra.Count);
            if (missing > 0 || nullSprites > 0 || duplicatePaths.Count > 0)
                throw new InvalidOperationException("V1 visual catalog is incomplete. See " + ReportPath);
        }

        static void BuildAtlases(Dictionary<string, List<SpriteRef>> groups)
        {
            string[] races =
            {
                "dwarf", "elf", "groshak", "korax", "lincer", "goblin", "draxxis", "human", "orc", "gnoll"
            };
            for (int i = 0; i < races.Length; i++)
            {
                string race = races[i];
                string root = "Assets/Tharvok/Art/Characters/" + race;
                Atlas("Assets/Tharvok/Art/Characters/" + race + "/base.spriteatlas", new[] { root + "/base.png" });
                Atlas("Assets/Tharvok/Art/Characters/" + race + "/Rank1/Rank1.spriteatlas", FolderPngs(root + "/Rank1"));
                Atlas("Assets/Tharvok/Art/Characters/" + race + "/Rank2/Rank2.spriteatlas", FolderPngs(root + "/Rank2"));
            }

            Atlas("Assets/Tharvok/Art/Items/weapons.spriteatlas", ItemPaths(groups, "items_weapon"));
            Atlas("Assets/Tharvok/Art/Items/armor.spriteatlas", ItemPaths(groups, "items_armor"));
            Atlas("Assets/Tharvok/Art/Items/accessories.spriteatlas", ItemPaths(groups, "items_accessory"));
        }

        static string[] ItemPaths(Dictionary<string, List<SpriteRef>> groups, string group)
        {
            var paths = new List<string>();
            if (!groups.TryGetValue(group, out List<SpriteRef> list))
                return paths.ToArray();
            for (int i = 0; i < list.Count; i++)
            {
                string path = AssetDatabase.GetAssetPath(list[i].Sprite);
                if (!string.IsNullOrEmpty(path))
                    paths.Add(path);
            }

            return paths.ToArray();
        }

        static string[] FolderPngs(string folder)
        {
            var list = new List<string>();
            CollectPng(folder, list);
            return list.ToArray();
        }

        static void Atlas(string assetPath, string[] pack)
        {
            if (pack == null || pack.Length == 0)
                return;
            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(assetPath);
            if (atlas == null)
            {
                atlas = new SpriteAtlas();
                AssetDatabase.CreateAsset(atlas, assetPath);
            }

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
            platform.textureCompression = TextureImporterCompression.Uncompressed;
            platform.overridden = true;
            atlas.SetPlatformSettings(platform);
            var objects = new List<UnityEngine.Object>();
            for (int i = 0; i < pack.Length; i++)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(pack[i]);
                if (sprite != null)
                    objects.Add(sprite);
            }

            atlas.Remove(atlas.GetPackables());
            if (objects.Count > 0)
                atlas.Add(objects.ToArray());
            EditorUtility.SetDirty(atlas);
        }

        static void Add(Dictionary<string, List<SpriteRef>> groups, string group, string id, Sprite sprite)
        {
            if (!groups.TryGetValue(group, out List<SpriteRef> list))
            {
                list = new List<SpriteRef>();
                groups[group] = list;
            }

            list.Add(new SpriteRef { Id = id, Sprite = sprite });
        }

        static void NotePath(string path, HashSet<string> paths, List<string> duplicates, HashSet<string> expected)
        {
            if (string.IsNullOrEmpty(path))
                return;
            expected.Add(path);
            if (!paths.Add(path))
                duplicates.Add(path);
        }

        static void CollectPng(string folder, List<string> into)
        {
            if (!Directory.Exists(folder))
                return;
            string[] files = Directory.GetFiles(folder, "*.png", SearchOption.AllDirectories);
            Array.Sort(files, StringComparer.Ordinal);
            for (int i = 0; i < files.Length; i++)
            {
                string asset = files[i].Replace('\\', '/');
                int mark = asset.IndexOf("Assets/", StringComparison.Ordinal);
                if (mark >= 0)
                    into.Add(asset.Substring(mark));
            }
        }

        static string ItemGroup(string id)
        {
            ItemCard card = V1Content.FindItem(id);
            if (card == null || string.IsNullOrEmpty(card.Slot))
                throw new InvalidOperationException("Item " + id + " has no GDD slot.");
            return "items_" + card.Slot;
        }

        static string Text(JsonNode node, string key)
        {
            JsonNode child = node == null ? null : node.Get(key);
            return child != null && child.Kind == JsonKind.String ? child.String ?? string.Empty : string.Empty;
        }

        static double Num(JsonNode node, string key)
        {
            JsonNode child = node == null ? null : node.Get(key);
            return child != null && child.Kind == JsonKind.Number ? child.Number : 0d;
        }
    }
}
