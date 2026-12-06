using System.IO;
using NUnit.Framework;
using Umbral.Application.Content;
using Umbral.Application.Catalog;

namespace Umbral.Tests.EditMode
{
    public sealed class CampaignWaveTests
    {
        [Test]
        public void Campaign_LoadsThreeHundredExplicitWaves()
        {
            string path = Path.Combine(
                UnityEngine.Application.dataPath,
                "Umbral/Resources/Umbral/Data/v1_waves.json");
            Assert.IsTrue(CampaignPlan.TryLoad(File.ReadAllText(path), out string error), error);
            Assert.AreEqual(24, CampaignPlan.Enemies().Count);
            Assert.AreEqual(0, CampaignPlan.RequiredStars("pass"));
            Assert.AreEqual(5, CampaignPlan.RequiredStars("forest"));
            Assert.AreEqual(10, CampaignPlan.RequiredStars("ridge"));
            AssertRoute("pass", 1672, 2753, 0, 29506, "siege");
            AssertRoute("forest", 1672, 3263, 440, 37768, "boss_fanal");
            AssertRoute("ridge", 1672, 3813, 0, 48685, "boss_basalt");
        }

        static void AssertRoute(string routeId, int spawns, int gold, int summons, int bossHp, string bossId)
        {
            var waves = CampaignPlan.Waves(routeId);
            Assert.AreEqual(100, waves.Count);
            Assert.AreEqual(spawns, CampaignPlan.SpawnTotal(routeId));
            Assert.AreEqual(gold, CampaignPlan.GoldTotal(routeId));
            Assert.AreEqual(summons, CampaignPlan.SummonTotal(routeId));
            Assert.AreEqual(bossHp, CampaignPlan.BossHp(routeId));
            Assert.AreEqual(bossId, waves[99].Groups[0].EnemyId);
            Assert.AreEqual(1, waves[99].Groups.Count);
            int stars = 0;
            int checkpoints = 0;
            for (int i = 0; i < waves.Count; i++)
            {
                int number = i + 1;
                Assert.AreEqual(number, waves[i].Number);
                Assert.IsTrue(waves[i].CeilHealth);
                if (number == 25 || number == 50 || number == 75)
                    Assert.AreEqual(1, CountMini(waves[i]));
                else if (number != 100)
                    Assert.AreEqual(0, CountMini(waves[i]));
                if (CampaignPlan.GrantsStar(routeId, number))
                    stars++;
                if (CampaignPlan.IsCheckpoint(routeId, number))
                    checkpoints++;
                string debut = CampaignPlan.Debut(routeId, number);
                Assert.LessOrEqual(CountNewNormals(debut), 1);
            }

            Assert.AreEqual(10, stars);
            Assert.AreEqual(10, checkpoints);
            Assert.IsTrue(CampaignPlan.GrantsStar(routeId, 10));
            Assert.IsTrue(CampaignPlan.IsCheckpoint(routeId, 99));
            Assert.IsFalse(CampaignPlan.IsCheckpoint(routeId, 100));
            WaveDefinition first = waves[0];
            Assert.AreEqual(5, first.Groups.Count);
            int firstGold = (int)first.ClearGold;
            for (int i = 0; i < first.Groups.Count; i++)
            {
                Assert.AreEqual("raider", first.Groups[i].EnemyId);
                firstGold += first.Groups[i].BountyGold;
            }

            Assert.AreEqual(0d, first.Groups[0].StartSeconds, 0.0001d);

            if (routeId == "pass")
                Assert.AreEqual(7, firstGold);
            Assert.AreEqual(1.35d, first.Groups[1].StartSeconds, 0.0001d);
            if (routeId == "pass")
            {
                string[] opening =
                {
                    "SSSSS", "SSSSS", "SSSSS", "SSSSS", "SCSSCS",
                    "CSSCSS", "SSCSSC", "SCSSCS", "CSSCSSC", "CBSSCBK"
                };
                for (int i = 0; i < opening.Length; i++)
                    Assert.AreEqual(opening[i], Codes(waves[i]), "wave " + (i + 1));
            }
        }

        static int CountNewNormals(string debut)
        {
            if (string.IsNullOrEmpty(debut))
                return 0;
            string[] ids = debut.Split(',');
            int normals = 0;
            for (int i = 0; i < ids.Length; i++)
            {
                if (!IsEliteOrBoss(ids[i]))
                    normals++;
            }

            return normals;
        }

        static bool IsEliteOrBoss(string id)
        {
            return id == "chieftain" || id == "siege" || id == "boss_fanal" || id == "boss_basalt"
                || id == "mini_vigilia" || id == "mini_fanal" || id == "mini_basalt";
        }

        static string Codes(WaveDefinition wave)
        {
            var text = new System.Text.StringBuilder();
            for (int i = 0; i < wave.Groups.Count; i++)
                text.Append(Code(wave.Groups[i].EnemyId));
            return text.ToString();
        }

        static char Code(string id)
        {
            switch (id)
            {
                case "raider": return 'S';
                case "runner": return 'C';
                case "armored": return 'B';
                case "chieftain": return 'K';
                default: return '?';
            }
        }

        static int CountMini(WaveDefinition wave)
        {
            int count = 0;
            for (int i = 0; i < wave.Groups.Count; i++)
            {
                string id = wave.Groups[i].EnemyId;
                if (id == "mini_vigilia" || id == "mini_fanal" || id == "mini_basalt")
                    count++;
            }

            return count;
        }
    }
}
