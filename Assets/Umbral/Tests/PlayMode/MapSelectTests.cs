using System.Collections;
using System.IO;
using NUnit.Framework;
using Umbral.Presentation.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Umbral.Tests.PlayMode
{
    public sealed class MapSelectTests
    {
        [UnityTest]
        public IEnumerator Menu_ShowsQuit_AndRouteMapsWithStars()
        {
            string directory = Path.Combine(UnityEngine.Application.temporaryCachePath, "umbral-maps");
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
            ProfileService.UseDirectory(directory);
            SceneManager.LoadScene("MainMenu");
            yield return null;
            yield return null;

            GameObject quit = GameObject.Find("QuitButton");
            Assert.IsNotNull(quit, "QuitButton is missing.");
            Assert.AreEqual("Salir", quit.GetComponentInChildren<TMPro.TMP_Text>().text);
            Capture("menu_quit.png");

            GameObject.Find("PlayButton").GetComponent<Button>().onClick.Invoke();
            yield return null;

            GameObject pass = GameObject.Find("Route_pass");
            GameObject forest = GameObject.Find("Route_forest");
            GameObject ridge = GameObject.Find("Route_ridge");
            Assert.IsNotNull(pass);
            Assert.IsNotNull(forest);
            Assert.IsNotNull(ridge);
            Image map = pass.transform.Find("Map").GetComponent<Image>();
            Assert.IsNotNull(map.sprite, "The pass map sprite is missing.");
            Assert.AreEqual(10, pass.transform.Find("Stars").childCount);
            Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name);
            forest.GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name);
            Capture("map_select.png");
        }

        static void Capture(string fileName)
        {
            string shot = Path.Combine(Directory.GetParent(UnityEngine.Application.dataPath).FullName, "Docs/QA/V1_1", fileName);
            Directory.CreateDirectory(Path.GetDirectoryName(shot));
            Camera camera = Camera.main;
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            RenderMode previousMode = RenderMode.ScreenSpaceOverlay;
            Camera previousCamera = null;
            if (canvas != null && camera != null)
            {
                previousMode = canvas.renderMode;
                previousCamera = canvas.worldCamera;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 10f;
            }

            Canvas.ForceUpdateCanvases();
            var target = new RenderTexture(1920, 1080, 24);
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            image.Apply();
            File.WriteAllBytes(shot, image.EncodeToPNG());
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
