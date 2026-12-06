using System.Collections;
using System.Globalization;
using System.IO;
using System.Text;
using NUnit.Framework;
using Umbral.Domain.Combat;
using Umbral.Presentation.Battle;
using Umbral.Presentation.UI;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Umbral.Tests.PlayMode
{
    public sealed class Sprint5FlowTests
    {
        [UnityTest]
        public IEnumerator PauseResizeAndProjectilePool_StayWithinBounds()
        {
            string directory = Path.Combine(UnityEngine.Application.temporaryCachePath, "umbral-s5");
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
            BattleWorldView world = Object.FindAnyObjectByType<BattleWorldView>();
            Assert.IsNotNull(battle);
            Assert.IsNotNull(world);
            int frozen = battle.TickCount;
            battle.Shortcut("pause");
            yield return null;
            yield return null;
            Assert.AreEqual(frozen, battle.TickCount, "Pause holds the tick.");
            battle.Shortcut("pause");
            Assert.IsFalse(battle.Paused, "Resume clears pause. focused=" + UnityEngine.Application.isFocused);
            float deadline = Time.realtimeSinceStartup + 1.25f;
            while (battle.TickCount == frozen && Time.realtimeSinceStartup < deadline)
                yield return null;

            Assert.Greater(battle.TickCount, frozen, "Resume advances the tick. paused=" + battle.Paused);

            battle.SendMessage("OnApplicationFocus", false);
            Assert.IsFalse(battle.Paused, "Losing focus keeps the run going.");
            int background = battle.TickCount;
            float farming = Time.realtimeSinceStartup + 0.4f;
            while (battle.TickCount == background && Time.realtimeSinceStartup < farming)
                yield return null;
            Assert.Greater(battle.TickCount, background, "Background keeps farming.");

            Screen.SetResolution(1366, 768, false);
            yield return null;
            yield return null;
            Assert.IsNotNull(GameObject.Find("StartWaveButton"));
            Assert.IsNotNull(GameObject.Find("Roster_defender"));
            Assert.IsNotNull(GameObject.Find("MapWindow"));

            var attack = new BattleEvent
            {
                Kind = BattleEventKind.Attacked,
                X = 2d,
                Y = 2d,
                OtherX = 6d,
                OtherY = 4d
            };
            for (int i = 0; i < 200; i++)
                world.PlayAttack(attack);
            Assert.LessOrEqual(world.ActiveProjectiles, 128);
            Assert.Greater(world.ActiveProjectiles, 0);

            long memory = Profiler.GetTotalAllocatedMemoryLong();
            var samples = new float[40];
            battle.Shortcut("wave");
            for (int i = 0; i < samples.Length; i++)
            {
                yield return null;
                samples[i] = Time.unscaledDeltaTime * 1000f;
            }

            System.Array.Sort(samples);
            float p95 = samples[(int)System.Math.Ceiling(0.95d * samples.Length) - 1];
            var report = new StringBuilder();
            report.AppendLine("frames=40");
            report.AppendLine("p95_ms=" + p95.ToString("0.###", CultureInfo.InvariantCulture));
            report.AppendLine("allocated=" + memory);
            report.AppendLine("projectiles=" + world.ActiveProjectiles);
            report.AppendLine("desktop_budget_ms=16.7");
            string folder = Path.Combine(Directory.GetParent(UnityEngine.Application.dataPath).FullName, "Docs/QA/S5");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "frames.txt"), report.ToString());
            Assert.Less(p95, 50f, "A frame past 50 ms is a stall, not the 60 fps goal. " + report);
        }
    }
}
