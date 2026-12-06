using System.Collections;
using System.IO;
using NUnit.Framework;
using Umbral.Application.Content;
using Umbral.Infrastructure.UnityAdapters;
using Umbral.Presentation.UI;
using UnityEngine;
using UnityEngine.TestTools;

namespace Umbral.Tests.PlayMode
{
    public sealed class BestiaryTests
    {
        static readonly string[] Scheduled =
        {
            "raider", "runner", "armored", "wraith", "harpy", "chieftain",
            "stalker", "regenerating", "rune_bearer", "brood", "purifier", "abyssal",
            "stone_guard", "rage", "ash_shell", "healer", "mist_beast", "banner",
            "mini_vigilia", "mini_fanal", "mini_basalt",
            "siege", "boss_fanal", "boss_basalt"
        };

        [UnityTest]
        public IEnumerator TwentyFourEnemies_ResolveDistinctSprites()
        {
            string json = File.ReadAllText(Path.Combine(
                UnityEngine.Application.dataPath, "Umbral/Resources/Umbral/Data/v1_waves.json"));
            Assert.IsTrue(CampaignPlan.TryLoad(json, out string error), error);
            Assert.AreEqual("mini", CampaignPlan.Threat("pass", 25));
            Assert.AreEqual("boss", CampaignPlan.Threat("pass", 100));
            Assert.AreEqual("mini", CampaignPlan.Threat("forest", 50));
            Assert.AreEqual("boss", CampaignPlan.Threat("ridge", 100));
            Assert.AreEqual(string.Empty, CampaignPlan.Threat("pass", 1));

            UmbralAssetCatalog catalog = ArtSkin.Catalog;
            Assert.IsNotNull(catalog);
            var root = new GameObject("Bestiary");
            var cameraGo = new GameObject("BestiaryCamera");
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5.6f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.12f, 0.1f, 0.08f, 1f);
            camera.transform.position = new Vector3(0f, 0f, -10f);

            for (int i = 0; i < Scheduled.Length; i++)
            {
                Sprite sprite = catalog.FindSprite("enemies", Scheduled[i]);
                Assert.IsNotNull(sprite, Scheduled[i]);
                Assert.AreEqual(Scheduled[i], sprite.name);
                var go = new GameObject(Scheduled[i]);
                go.transform.SetParent(root.transform, false);
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                int column = i % 6;
                int row = i / 6;
                go.transform.position = new Vector3(-5.5f + column * 2.2f, 3.5f - row * 2.3f, 0f);
            }

            Sprite siege = catalog.FindSprite("enemies", "siege");
            Sprite raider = catalog.FindSprite("enemies", "raider");
            Assert.GreaterOrEqual(siege.rect.height, 500f);
            Assert.Less(raider.rect.height, 450f);
            Assert.IsNotNull(catalog.FindSprite("enemies", "brood_spawn"));
            Assert.IsNotNull(catalog.FindSprite("enemies", "fanal_spawn"));
            Assert.IsNotNull(catalog.FindSprite("enemies", "siege_enraged"));
            Assert.IsNotNull(catalog.FindSprite("enemies", "boss_basalt_air"));
            Sprite basalt = catalog.FindSprite("enemies", "mini_basalt");
            Sprite arcane = catalog.FindSprite("enemies", "siege_arcane_alt");
            Assert.AreEqual("mini_basalt", basalt.name);
            Assert.AreEqual("siege_arcane_alt", arcane.name);
            Assert.AreNotEqual(basalt.GetInstanceID(), arcane.GetInstanceID());
            Assert.IsNotNull(catalog.FindSprite("ui", "icon_boss"));
            Assert.IsNotNull(catalog.FindSprite("ui", "icon_miniboss"));
            Assert.IsNotNull(catalog.FindSprite("ui", "icon_terrain_plain"));
            Assert.IsNotNull(catalog.FindAudio("sfx_gate_leak"));
            Assert.IsNotNull(catalog.FindAudio("sfx_boss_warning"));
            Assert.IsNotNull(catalog.FindAudio("sfx_miniboss_warning"));

            string folder = Path.Combine(Directory.GetParent(UnityEngine.Application.dataPath).FullName, "Docs/QA/V1_1");
            Directory.CreateDirectory(folder);
            var rt = new RenderTexture(1920, 1080, 24);
            camera.targetTexture = rt;
            camera.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(folder, "bestiary_24.png"), tex.EncodeToPNG());
            camera.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(cameraGo);
            yield return null;
        }
    }
}
