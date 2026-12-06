using System.Collections;
using System.IO;
using NUnit.Framework;
using TMPro;
using Umbral.Presentation.Battle;
using Umbral.Presentation.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Umbral.Tests.PlayMode
{
    public sealed class Sprint4LayoutTests
    {
        static readonly int[] Widths = { 1920, 1600, 1280, 1366, 2400, 1440 };
        static readonly int[] Heights = { 1080, 900, 720, 768, 1080, 1080 };

        [UnityTest]
        public IEnumerator BattleHud_LeavesTheMapFree_AtEveryTargetSize()
        {
            string directory = Path.Combine(UnityEngine.Application.temporaryCachePath, "umbral-s4");
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
            ProfileService.UseDirectory(directory);
            SceneManager.LoadScene("MainMenu");
            yield return null;
            yield return null;
            GameObject.Find("PlayButton").GetComponent<Button>().onClick.Invoke();
            yield return null;
            GameObject.Find("Route_pass").GetComponent<Button>().onClick.Invoke();
            yield return null;
            yield return null;

            BattleShellController battle = Object.FindAnyObjectByType<BattleShellController>();
            Assert.IsNotNull(battle);
            TMP_Text start = GameObject.Find("StartWaveButton").GetComponentInChildren<TMP_Text>();
            StringAssert.Contains("Saqueador", start.text);
            StringAssert.Contains("×5", start.text);
            AssertMin("StartWaveButton");
            AssertMin("Roster_archer");
            AssertNoOverlap("StartWaveButton");
            AssertNoOverlap("Roster_archer");

            for (int i = 0; i < Widths.Length; i++)
                Assert.IsTrue(HudFrame.MapFits(Widths[i], Heights[i], 1f), Widths[i] + "x" + Heights[i]);
            Assert.IsTrue(HudFrame.MapFits(1440f, 1080f, 1.6f), "Large text still leaves a field on 4:3.");

            var host = new GameObject("LongHost", typeof(RectTransform));
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            host.transform.SetParent(canvas.transform, false);
            var hostRect = host.GetComponent<RectTransform>();
            hostRect.sizeDelta = new Vector2(420f, 240f);
            var column = host.AddComponent<VerticalLayoutGroup>();
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            string caption = new string('M', 48) + " Defensor del Bastión de la Vigilia Eterna";
            Button longButton = UiFactory.Button("LongCaption", host.transform, UiFactory.FindFont(), caption, () => { });
            LayoutRebuilder.ForceRebuildLayoutImmediate(hostRect);
            Assert.GreaterOrEqual(longButton.GetComponent<LayoutElement>().minHeight, 112f);
            Assert.LessOrEqual(longButton.GetComponent<RectTransform>().rect.width, hostRect.rect.width + 1f);

            string folder = Path.Combine(Directory.GetParent(UnityEngine.Application.dataPath).FullName, "Docs/QA/S4");
            Directory.CreateDirectory(folder);
            for (int i = 0; i < Widths.Length; i++)
            {
                Screen.SetResolution(Widths[i], Heights[i], false);
                yield return null;
                yield return null;
                AssertNoOverlap("StartWaveButton");
                AssertNoOverlap("Roster_defender");
                Capture(Camera.main, Path.Combine(folder, Widths[i] + "x" + Heights[i] + ".png"), Widths[i], Heights[i]);
            }

            battle.Shortcut("pause");
            Assert.IsTrue(battle.Paused, "The pause shortcut freezes the battle.");
            battle.Shortcut("speed2");
            StringAssert.Contains("2x", GameObject.Find("SpeedButton").GetComponentInChildren<TMP_Text>().text);
            battle.Shortcut("speed1");
            StringAssert.Contains("1x", GameObject.Find("SpeedButton").GetComponentInChildren<TMP_Text>().text);
            battle.Shortcut("back");
            Assert.IsNotNull(GameObject.Find("AbandonCancel"));
            battle.Shortcut("back");
            Assert.IsNull(GameObject.Find("AbandonOverlay"));
        }

        static void AssertMin(string name)
        {
            LayoutElement layout = GameObject.Find(name).GetComponent<LayoutElement>();
            Assert.IsNotNull(layout, name);
            Assert.GreaterOrEqual(layout.minHeight, 112f, name);
        }

        static void AssertNoOverlap(string name)
        {
            Rect map = ScreenRect(GameObject.Find("MapWindow").GetComponent<RectTransform>());
            Rect control = ScreenRect(GameObject.Find(name).GetComponent<RectTransform>());
            bool overlaps = map.xMin < control.xMax - 4f
                && map.xMax > control.xMin + 4f
                && map.yMin < control.yMax - 4f
                && map.yMax > control.yMin + 4f;
            Assert.IsFalse(overlaps, name + " covers the field.");
        }

        static Rect ScreenRect(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        static void Capture(Camera camera, string path, int width, int height)
        {
            if (camera == null)
                return;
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
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            File.WriteAllBytes(path, image.EncodeToPNG());
            camera.targetTexture = previousTarget;
            RenderTexture.active = null;
            if (canvas != null)
            {
                canvas.renderMode = previousMode;
                canvas.worldCamera = previousCamera;
            }

            Object.Destroy(image);
            Object.Destroy(target);
        }
    }
}
