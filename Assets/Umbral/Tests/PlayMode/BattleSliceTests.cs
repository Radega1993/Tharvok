using System.Collections;
using System.IO;
using NUnit.Framework;
using Umbral.Presentation.Battle;
using Umbral.Presentation.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Umbral.Tests.PlayMode
{
    public sealed class BattleSliceTests
    {
        [UnityTest]
        public IEnumerator Menu_OpensBattle_PlacementAndResize()
        {
            UseFreshProfile();
            SceneManager.LoadScene("MainMenu");
            yield return null;
            yield return null;

            GameObject play = GameObject.Find("PlayButton");
            Assert.IsNotNull(play);
            string menuShot = Evidence("menu_1920.png");
            Capture(Camera.main, menuShot, 1920, 1080);
            play.GetComponent<Button>().onClick.Invoke();
            yield return null;
            GameObject route = GameObject.Find("Route_pass");
            Assert.IsNotNull(route, "The campaign did not offer the pass.");
            route.GetComponent<Button>().onClick.Invoke();
            yield return null;
            yield return null;

            Assert.AreEqual("Battle", SceneManager.GetActiveScene().name);
            BattleShellController battle = Object.FindAnyObjectByType<BattleShellController>();
            Assert.IsNotNull(battle);
            Assert.IsTrue(battle.CombatSimulationEnabled);
            Assert.AreEqual(220, battle.Gold);
            Assert.AreEqual(20d, battle.GateHp, 0.001d);
            Assert.IsNotNull(GameObject.Find("GoldLabel"));
            Assert.IsNotNull(GameObject.Find("GateLabel"));
            Assert.IsNotNull(GameObject.Find("StartWaveButton"));
            Assert.IsNotNull(GameObject.Find("Roster_defender"));
            AssertMinHeight("StartWaveButton", 112f);
            AssertMinHeight("Roster_archer", 112f);

            battle.SelectRoster("defender");
            Assert.AreEqual(1.7f, battle.SelectedRange, 0.001f);
            Assert.IsTrue(Object.FindAnyObjectByType<BattleWorldView>().RangeVisible);

            Camera camera = Camera.main;
            Vector3 screen = camera.WorldToScreenPoint(new Vector3(6.5f, 6.5f, 0f));
            battle.PointerDown(new Vector2(screen.x, screen.y), -1);
            Assert.AreEqual(165, battle.Gold, "Mouse placement did not spend gold.");
            yield return null;

            battle.SelectRoster("archer");
            Vector3 archerScreen = camera.WorldToScreenPoint(new Vector3(8.5f, 7.5f, 0f));
            battle.PointerDown(new Vector2(archerScreen.x, archerScreen.y), 0);
            Assert.AreEqual(100, battle.Gold, "Touch placement did not spend gold.");

            battle.SelectRoster("runemage");
            battle.ActivateSlot("p03");
            var status = GameObject.Find("BattleStatus").GetComponent<TMPro.TMP_Text>();
            StringAssert.Contains("ocupada", status.text);
            Assert.AreEqual(100, battle.Gold);

            Capture(camera, Evidence("battle_1920.png"), 1920, 1080);
            camera.pixelRect = new Rect(0f, 0f, 1280f, 720f);
            BattleCameraFit fit = camera.GetComponent<BattleCameraFit>();
            fit.SetMap(20, 12);
            Assert.GreaterOrEqual(camera.orthographicSize, 6f);
            Assert.IsTrue(GameObject.Find("Roster_runemage").activeInHierarchy);
            Capture(camera, Evidence("battle_1280.png"), 1280, 720);
            Assert.IsTrue(new FileInfo(Evidence("battle_1920.png")).Length > 1000);
            Assert.IsTrue(new FileInfo(Evidence("battle_1280.png")).Length > 1000);

            battle.Pump(80);
            string wave = Path.Combine(Directory.GetParent(UnityEngine.Application.dataPath).FullName, "Docs/QA/S3/battle_wave.png");
            Directory.CreateDirectory(Path.GetDirectoryName(wave));
            Capture(camera, wave, 1920, 1080);
            Assert.IsTrue(new FileInfo(wave).Length > 1000);
        }

        static void UseFreshProfile()
        {
            string directory = Path.Combine(UnityEngine.Application.temporaryCachePath, "umbral-slice");
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
            ProfileService.UseDirectory(directory);
        }

        static void AssertMinHeight(string name, float min)
        {
            GameObject go = GameObject.Find(name);
            Assert.IsNotNull(go, name);
            LayoutElement layout = go.GetComponent<LayoutElement>();
            Assert.IsNotNull(layout, name);
            Assert.GreaterOrEqual(layout.minHeight, min);
        }

        static string Evidence(string name)
        {
            string directory = Path.Combine(Directory.GetParent(UnityEngine.Application.dataPath).FullName, "Docs/QA/S1");
            Directory.CreateDirectory(directory);
            return Path.Combine(directory, name);
        }

        static void Capture(Camera camera, string path, int width, int height)
        {
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            RenderMode previousMode = RenderMode.ScreenSpaceOverlay;
            Camera previousCamera = null;
            if (canvas != null)
            {
                previousMode = canvas.renderMode;
                previousCamera = canvas.worldCamera;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 10f;
            }

            Canvas.ForceUpdateCanvases();
            var target = new RenderTexture(width, height, 24);
            RenderTexture previousTarget = camera.targetTexture;
            RenderTexture previousActive = RenderTexture.active;
            camera.targetTexture = target;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            File.WriteAllBytes(path, image.EncodeToPNG());
            camera.targetTexture = previousTarget;
            RenderTexture.active = previousActive;
            Object.Destroy(image);
            Object.Destroy(target);
            if (canvas != null)
            {
                canvas.renderMode = previousMode;
                canvas.worldCamera = previousCamera;
            }
        }
    }
}
