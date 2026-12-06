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
    public sealed class MainMenuFlowTests
    {
        [UnityTest]
        public IEnumerator MainMenu_OpensBattle_WithoutCombat()
        {
            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
            yield return null;
            string directory = Path.Combine(UnityEngine.Application.temporaryCachePath, "umbral-menu");
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
            ProfileService.UseDirectory(directory);

            SceneManager.LoadScene("MainMenu");
            yield return null;
            yield return null;

            Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name);
            var play = GameObject.Find("PlayButton");
            Assert.IsNotNull(play, "PlayButton is missing.");
            var scaler = Object.FindAnyObjectByType<CanvasScaler>();
            Assert.IsNotNull(scaler);
            Assert.AreEqual(CanvasScaler.ScaleMode.ScaleWithScreenSize, scaler.uiScaleMode);
            Assert.AreEqual(new Vector2(1920f, 1080f), scaler.referenceResolution);
            Assert.AreEqual(0.5f, scaler.matchWidthOrHeight, 0.001f);
            Assert.IsNotNull(Object.FindAnyObjectByType<SafeAreaFitter>());
            var menuCamera = Camera.main;
            Assert.IsNotNull(menuCamera);
            Assert.IsTrue(menuCamera.orthographic);

            string shot = Path.Combine(ProjectRoot(), "Docs/QA/S0/mainmenu.png");
            Directory.CreateDirectory(Path.GetDirectoryName(shot));
            CaptureMenu(menuCamera, shot);
            Assert.IsTrue(new FileInfo(shot).Length > 1000, "Menu screenshot was not written.");

            play.GetComponent<Button>().onClick.Invoke();
            yield return null;
            GameObject route = GameObject.Find("Route_pass");
            Assert.IsNotNull(route);
            route.GetComponent<Button>().onClick.Invoke();
            yield return null;
            yield return null;

            Assert.AreEqual("Battle", SceneManager.GetActiveScene().name);
            var battle = Object.FindAnyObjectByType<BattleShellController>();
            Assert.IsNotNull(battle);
            Assert.IsTrue(battle.CombatSimulationEnabled);
            Assert.AreEqual(220, battle.Gold);
            Assert.IsNotNull(GameObject.Find("BackButton"));
            Assert.IsNotNull(GameObject.Find("GoldLabel"));
            var battleCamera = Camera.main;
            Assert.IsNotNull(battleCamera);
            Assert.IsTrue(battleCamera.orthographic);
            Assert.Greater(battleCamera.orthographicSize, 5f);
        }

        static string ProjectRoot()
        {
            return Directory.GetParent(UnityEngine.Application.dataPath).FullName;
        }

        static void CaptureMenu(Camera camera, string path)
        {
            var canvas = Object.FindAnyObjectByType<Canvas>();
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
            const int width = 1920;
            const int height = 1080;
            var target = new RenderTexture(width, height, 24);
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            camera.targetTexture = target;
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
