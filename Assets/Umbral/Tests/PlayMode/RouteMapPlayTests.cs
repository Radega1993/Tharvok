using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using Umbral.Presentation.Battle;
using Umbral.Presentation.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Umbral.Tests.PlayMode
{
    public sealed class RouteMapPlayTests
    {
        [UnityTest]
        public IEnumerator Pass_LoadsThePaintedRoad_AndARaiderFollowsIt()
        {
            string directory = Path.Combine(UnityEngine.Application.temporaryCachePath, "umbral-map-play");
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
            ProfileService.UseDirectory(directory);
            GameLaunch.RouteId = "pass";
            BattleMapView.DebugRoad = true;
            SceneManager.LoadScene("MainMenu");
            yield return null;
            yield return null;
            GameObject.Find("PlayButton").GetComponent<Button>().onClick.Invoke();
            yield return null;
            GameObject.Find("Route_pass").GetComponent<Button>().onClick.Invoke();
            yield return null;
            yield return null;

            Assert.IsNotNull(GameObject.Find("MapPlate"));
            Assert.IsNotNull(GameObject.Find("RoadDebug"));
            Assert.AreEqual(16, CountNamed("platform"));
            Capture(Camera.main, Shot("pass_debug.png"));
            BattleMapView.DebugRoad = false;
            SceneManager.LoadScene("MainMenu");
            yield return null;
            yield return null;
            GameObject.Find("PlayButton").GetComponent<Button>().onClick.Invoke();
            yield return null;
            GameObject.Find("Route_pass").GetComponent<Button>().onClick.Invoke();
            yield return null;
            yield return null;
            Assert.IsNull(GameObject.Find("RoadDebug"));
            Capture(Camera.main, Shot("pass.png"));
            BattleShellController battle = Object.FindAnyObjectByType<BattleShellController>();
            battle.SelectRoster("defender");
            battle.ActivateSlot("p01");
            battle.SelectRoster("archer");
            battle.ActivateSlot("p01");
            var status = GameObject.Find("BattleStatus").GetComponent<TMPro.TMP_Text>();
            StringAssert.Contains("ocupada", status.text);

            battle.StartWave();
            battle.Pump(15);
            Vector3 early = EnemyNearRoad();
            battle.Pump(20);
            Vector3 later = EnemyNearRoad();
            Assert.Greater(later.x, early.x + 0.35f, "The enemy left the road or stayed put. early=" + early + " later=" + later);
            Assert.Less(Mathf.Abs(later.y - early.y), 0.6f);
        }

        [UnityTest]
        public IEnumerator Drag_MovesOntoAFreePad_AndRejectsTheOccupiedOne()
        {
            string directory = Path.Combine(UnityEngine.Application.temporaryCachePath, "umbral-map-drag");
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
            ProfileService.UseDirectory(directory);
            BattleMapView.DebugRoad = false;
            SceneManager.LoadScene("MainMenu");
            yield return null;
            yield return null;
            GameObject.Find("PlayButton").GetComponent<Button>().onClick.Invoke();
            yield return null;
            GameObject.Find("Route_pass").GetComponent<Button>().onClick.Invoke();
            yield return null;
            yield return null;

            BattleShellController battle = Object.FindAnyObjectByType<BattleShellController>();
            Camera camera = Camera.main;
            battle.SelectRoster("defender");
            battle.ActivateSlot("p04");
            battle.SelectRoster("archer");
            battle.ActivateSlot("p05");
            Vector3 from = camera.WorldToScreenPoint(new Vector3(5.8f, 7.1f, 0f));
            Vector3 blocked = camera.WorldToScreenPoint(new Vector3(7.7f, 5.7f, 0f));
            Vector3 free = camera.WorldToScreenPoint(new Vector3(7.7f, 8.7f, 0f));
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            MethodInfo begin = typeof(BattleShellController).GetMethod("BeginPointer", flags);
            MethodInfo hold = typeof(BattleShellController).GetMethod("HoldDrag", flags);
            MethodInfo end = typeof(BattleShellController).GetMethod("EndPointer", flags);
            begin.Invoke(battle, new object[] { new Vector2(from.x, from.y) });
            hold.Invoke(battle, new object[] { new Vector2(from.x + 40f, from.y) });
            end.Invoke(battle, new object[] { new Vector2(blocked.x, blocked.y) });
            yield return null;
            Transform defender = GameObject.Find("defender_t1_1") != null
                ? GameObject.Find("defender_t1_1").transform
                : FindBody("defender");
            Assert.IsNotNull(defender);
            Assert.Less(Vector2.Distance(defender.position, new Vector2(5.8f, 7.1f)), 0.8f);

            begin.Invoke(battle, new object[] { new Vector2(from.x, from.y) });
            hold.Invoke(battle, new object[] { new Vector2(from.x + 40f, from.y) });
            end.Invoke(battle, new object[] { new Vector2(free.x, free.y) });
            yield return null;
            defender = FindBody("defender");
            Assert.Less(Vector2.Distance(defender.position, new Vector2(7.7f, 8.7f)), 0.8f);
        }

        [UnityTest]
        public IEnumerator ForestAndRidge_ShowSixteenPads()
        {
            string directory = Path.Combine(UnityEngine.Application.temporaryCachePath, "umbral-map-other");
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
            ProfileService.UseDirectory(directory);
            BattleMapView.DebugRoad = false;
            yield return OpenAndCount("forest");
            Capture(Camera.main, Shot("forest.png"));
            yield return OpenAndCount("ridge");
            Capture(Camera.main, Shot("ridge.png"));
        }

        static IEnumerator OpenAndCount(string routeId)
        {
            SceneManager.LoadScene("MainMenu");
            yield return null;
            yield return null;
            if (ProfileService.Profile != null)
                ProfileService.Profile.Stars = 10;
            GameObject.Find("PlayButton").GetComponent<Button>().onClick.Invoke();
            yield return null;
            GameObject.Find("Route_" + routeId).GetComponent<Button>().onClick.Invoke();
            yield return null;
            yield return null;
            Assert.AreEqual("Battle", SceneManager.GetActiveScene().name, routeId);
            GameObject plate = GameObject.Find("MapPlate");
            Assert.IsNotNull(plate, routeId);
            StringAssert.Contains(routeId, plate.GetComponent<SpriteRenderer>().sprite.texture.name);
            Assert.AreEqual(16, CountNamed("platform"), routeId);
        }

        static int CountNamed(string name)
        {
            int count = 0;
            var all = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name == name)
                    count++;
            }

            return count;
        }

        static Vector3 EnemyNearRoad()
        {
            var all = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None);
            Vector3 best = Vector3.zero;
            float bestX = 999f;
            bool found = false;
            for (int i = 0; i < all.Length; i++)
            {
                string name = all[i].gameObject.name;
                if (!name.Contains("raider") && !name.Contains("runner") && !name.Contains("scout") && !name.Contains("brute"))
                    continue;
                if (all[i].transform.position.x < bestX)
                {
                    bestX = all[i].transform.position.x;
                    best = all[i].transform.position;
                    found = true;
                }
            }

            Assert.IsTrue(found, "No enemy was on the road.");
            return best;
        }

        static string Shot(string name)
        {
            string directory = Path.Combine(Directory.GetParent(UnityEngine.Application.dataPath).FullName, "Docs/QA/maps");
            Directory.CreateDirectory(directory);
            return Path.Combine(directory, name);
        }

        static void Capture(Camera camera, string path)
        {
            var target = new RenderTexture(1920, 1080, 24);
            RenderTexture previousTarget = camera.targetTexture;
            RenderTexture previousActive = RenderTexture.active;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            image.Apply();
            File.WriteAllBytes(path, image.EncodeToPNG());
            camera.targetTexture = previousTarget;
            RenderTexture.active = previousActive;
            Object.Destroy(image);
            Object.Destroy(target);
        }

        static Transform FindBody(string prefix)
        {
            var all = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name.StartsWith(prefix))
                    return all[i];
            }

            return null;
        }
    }
}
