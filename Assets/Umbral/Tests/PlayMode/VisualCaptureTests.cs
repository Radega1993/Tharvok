using System.Collections;
using System.IO;
using NUnit.Framework;
using Umbral.Application.Content;
using Umbral.Presentation.UI;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Umbral.Tests.PlayMode
{
    public sealed class VisualCaptureTests
    {
        static readonly string[] Races =
        {
            "dwarf", "elf", "groshak", "korax", "lincer", "goblin", "draxxis", "human", "orc", "gnoll"
        };

        static readonly string[] Classes =
        {
            "assassin", "berserker", "warlock", "knight", "sentinel", "shaman",
            "cleric", "druid", "mage", "paladin", "templar", "necromancer"
        };

        [UnityTest]
        public IEnumerator CaptureRaces_Classes_Items_AndSixMiniatures()
        {
            Directory.CreateDirectory("Docs/QA/V1Art");
            string root = Path.Combine("Assets", "Umbral", "Resources", "Umbral", "Data");
            Assert.IsTrue(V1Content.TryParse(
                File.ReadAllText(Path.Combine(root, "v1_races.json")),
                File.ReadAllText(Path.Combine(root, "v1_classes.json")),
                File.ReadAllText(Path.Combine(root, "v1_items.json")),
                File.ReadAllText(Path.Combine(root, "v1_economy.json")),
                out string error), error);
            yield return null;
            ShootRow(Races, 1, string.Empty, string.Empty, 1920, 1080, "Docs/QA/V1Art/races_1920.png", false);
            ShootRow(Races, 1, string.Empty, string.Empty, 1280, 720, "Docs/QA/V1Art/races_1280.png", true);
            ShootRow(Classes, 36, "elf", string.Empty, 1920, 1080, "Docs/QA/V1Art/elf_classes.png", false);
            ShootRow(new[] { "assassin_shadow", "assassin_executioner" }, 67, "elf", "branch", 1920, 1080, "Docs/QA/V1Art/elf_assassin_branches.png", false);
            ShootBranches(1920, 1080, "Docs/QA/V1Art/elf_branches.png");
            ShootItems(1920, 1080, "Docs/QA/V1Art/items_grid.png");
            ShootMiniatures(1920, 1080, "Docs/QA/V1Art/battle_six.png");
            ShootMiniatures(1280, 720, "Docs/QA/V1Art/battle_six_1280.png");
            Assert.IsTrue(new FileInfo("Docs/QA/V1Art/races_1920.png").Length > 1000);
            Assert.IsNotNull(ArtBindings.Body("dwarf"));
            Assert.IsNotNull(ArtBindings.Character("elf", 36, "mage", string.Empty));
            Assert.IsNotNull(ArtBindings.Character("elf", 67, "mage", "mage_frost"));
            Assert.IsNull(ArtBindings.Character("elf", 67, "mage", "knight_vanguard"));
            Assert.IsNotNull(ArtBindings.ItemIcon("I001"));
            Assert.IsNotNull(ArtBindings.ItemIcon("I003"));
            Assert.IsNotNull(ArtBindings.ItemIcon("I100"));
            yield return null;
        }

        static void ShootRow(string[] ids, int level, string fixedRace, string mode, int width, int height, string path, bool safeArea)
        {
            var root = new GameObject("VisualShot");
            var cameraGo = new GameObject("VisualCamera");
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = height / 200f;
            camera.backgroundColor = new Color(0.08f, 0.07f, 0.06f, 1f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            float span = width / 100f;
            float step = ids.Length <= 1 ? 0f : Mathf.Min(1.65f, (span - 2.2f) / (ids.Length - 1));
            float left = -step * (ids.Length - 1) * 0.5f;
            for (int i = 0; i < ids.Length; i++)
            {
                string race = string.IsNullOrEmpty(fixedRace) ? ids[i] : fixedRace;
                string classId = string.IsNullOrEmpty(fixedRace) ? string.Empty : ids[i];
                string spec = mode == "branch" ? ids[i] : string.Empty;
                if (mode == "branch")
                    classId = "assassin";
                Sprite sprite = string.IsNullOrEmpty(fixedRace)
                    ? ArtBindings.Body(ids[i])
                    : ArtBindings.Character(race, level, classId, spec);
                Assert.IsNotNull(sprite, ids[i]);
                var go = new GameObject(ids[i]);
                go.transform.SetParent(root.transform, false);
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                go.transform.position = new Vector3(left + step * i, 0f, 0f);
            }

            if (safeArea)
                SafeBorder(root.transform, span, height / 100f);

            Save(camera, width, height, path);
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(cameraGo);
        }

        static readonly string[] Branches =
        {
            "assassin_shadow", "assassin_executioner", "berserker_ravager", "berserker_frenzy",
            "warlock_hex", "warlock_abyss", "knight_bastion", "knight_vanguard",
            "sentinel_sky", "sentinel_marksman", "shaman_storm", "shaman_totem",
            "cleric_luminary", "cleric_battle", "druid_roots", "druid_thorns",
            "mage_archmage", "mage_frost", "paladin_dawn", "paladin_oath",
            "templar_inquisitor", "templar_crusader", "necromancer_blight", "necromancer_soul"
        };

        static void ShootBranches(int width, int height, string path)
        {
            var root = new GameObject("BranchShot");
            var cameraGo = new GameObject("BranchCamera");
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = height / 200f;
            camera.backgroundColor = new Color(0.08f, 0.07f, 0.06f, 1f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            int columns = 12;
            for (int i = 0; i < Branches.Length; i++)
            {
                Sprite sprite = ArtBindings.Character("elf", 67, ParentOf(Branches[i]), Branches[i]);
                Assert.IsNotNull(sprite, Branches[i]);
                var go = new GameObject(Branches[i]);
                go.transform.SetParent(root.transform, false);
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                int column = i % columns;
                int row = i / columns;
                go.transform.position = new Vector3(-8.8f + column * 1.6f, 1.15f - row * 2.3f, 0f);
            }

            Save(camera, width, height, path);
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(cameraGo);
        }

        static string ParentOf(string branchId)
        {
            int mark = branchId.IndexOf('_');
            return mark < 0 ? branchId : branchId.Substring(0, mark);
        }

        static void ShootItems(int width, int height, string path)
        {
            var root = new GameObject("ItemShot");
            var cameraGo = new GameObject("ItemCamera");
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = height / 200f;
            camera.backgroundColor = new Color(0.08f, 0.07f, 0.06f, 1f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            int columns = 10;
            for (int n = 1; n <= 100; n++)
            {
                string id = "I" + n.ToString("000");
                Sprite sprite = ArtBindings.ItemIcon(id);
                Assert.IsNotNull(sprite, id);
                var go = new GameObject(id);
                go.transform.SetParent(root.transform, false);
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                int column = (n - 1) % columns;
                int row = (n - 1) / columns;
                go.transform.position = new Vector3(-7.65f + column * 1.7f, 4.3f - row * 0.95f, 0f);
                go.transform.localScale = Vector3.one * 0.36f;
            }

            Save(camera, width, height, path);
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(cameraGo);
        }

        static void ShootMiniatures(int width, int height, string path)
        {
            var root = new GameObject("BattleShot");
            var cameraGo = new GameObject("BattleCamera");
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 4.5f;
            camera.backgroundColor = new Color(0.16f, 0.2f, 0.12f, 1f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.transform.position = new Vector3(4.1f, 2.2f, -10f);
            Sprite pedestal = ArtSkin.Catalog == null ? null : ArtSkin.Catalog.FindSprite("terrain", "platform");
            for (int i = 0; i < 6; i++)
            {
                float x = 1.2f + i * 1.15f;
                if (pedestal != null)
                {
                    var pad = new GameObject("Pad" + i);
                    pad.transform.SetParent(root.transform, false);
                    var padRenderer = pad.AddComponent<SpriteRenderer>();
                    padRenderer.sprite = pedestal;
                    padRenderer.sortingOrder = 0;
                    pad.transform.position = new Vector3(x, 1.2f, 0f);
                    pad.transform.localScale = Vector3.one * 0.55f;
                }

                var go = new GameObject(Races[i]);
                go.transform.SetParent(root.transform, false);
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = ArtBindings.Body(Races[i]);
                renderer.sortingOrder = 10;
                Assert.IsNotNull(renderer.sprite, Races[i]);
                go.transform.position = new Vector3(x, 1.28f, 0f);
            }

            Save(camera, width, height, path);
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(cameraGo);
        }

        static void Save(Camera camera, int width, int height, string path)
        {
            var rt = new RenderTexture(width, height, 24);
            camera.targetTexture = rt;
            camera.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            camera.targetTexture = null;
            RenderTexture.active = null;
            Object.Destroy(rt);
            Object.Destroy(tex);
        }

        static void SafeBorder(Transform parent, float viewWidth, float viewHeight)
        {
            const float inset = 0.48f;
            const float thick = 0.08f;
            float innerW = viewWidth - inset * 2f;
            float innerH = viewHeight - inset * 2f;
            Bar(parent, 0f, innerH * 0.5f, innerW, thick);
            Bar(parent, 0f, -innerH * 0.5f, innerW, thick);
            Bar(parent, -innerW * 0.5f, 0f, thick, innerH);
            Bar(parent, innerW * 0.5f, 0f, thick, innerH);
        }

        static void Bar(Transform parent, float x, float y, float width, float height)
        {
            var frame = new GameObject("SafeFrame");
            frame.transform.SetParent(parent, false);
            var line = frame.AddComponent<SpriteRenderer>();
            line.sprite = White();
            line.color = new Color(0.9f, 0.75f, 0.4f, 0.9f);
            line.sortingOrder = 20;
            frame.transform.position = new Vector3(x, y, 0f);
            frame.transform.localScale = new Vector3(width, height, 1f);
        }

        static Sprite White()
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
        }
    }
}
