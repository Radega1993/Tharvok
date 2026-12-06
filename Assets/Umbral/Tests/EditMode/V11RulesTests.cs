using NUnit.Framework;
using Umbral.Application.Progression;
using Umbral.Application.Save;
using Umbral.Domain.Combat;
using Umbral.Domain.Content;
using Umbral.Domain.Progression;

namespace Umbral.Tests.EditMode
{
    public sealed class V11RulesTests
    {
        [Test]
        public void RecruitPrices_KeepTheFirstSix_AndCapTheRest()
        {
            Assert.AreEqual(10, V1Math.RecruitCost(0));
            Assert.AreEqual(15, V1Math.RecruitCost(1));
            Assert.AreEqual(23, V1Math.RecruitCost(2));
            Assert.AreEqual(34, V1Math.RecruitCost(3));
            Assert.AreEqual(51, V1Math.RecruitCost(4));
            Assert.AreEqual(76, V1Math.RecruitCost(5));
            Assert.AreEqual(100, V1Math.RecruitCost(6));
            Assert.AreEqual(175, V1Math.RecruitCost(9));
            Assert.AreEqual(300, V1Math.RecruitCost(14));
            Assert.AreEqual(425, V1Math.RecruitCost(19));
            Assert.AreEqual(500, V1Math.RecruitCost(22));
            Assert.AreEqual(500, V1Math.RecruitCost(40));
            Assert.AreEqual(15, V1Math.DirectedRecruitCost(10));
            Assert.AreEqual(23, V1Math.DirectedRecruitCost(15));
        }

        [Test]
        public void DirectedRecruit_SpendsTheMarkedPrice_AndIgnoresFreeHeroes()
        {
            var profile = new ProfileState { ProfileId = "v11", Purse = 10, TavernSeed = 1, TavernReady = true };
            Assert.IsTrue(TavernBook.TryRecruitHero(profile));
            Assert.AreEqual(1, profile.PurchaseCount);
            profile.Purse = 100;
            profile.Stars = 2;
            Assert.IsFalse(TavernBook.TryRecruitDirected(profile, "elf"));
            profile.Stars = 3;
            int before = profile.Purse;
            Assert.IsTrue(TavernBook.TryRecruitDirected(profile, "elf"));
            Assert.AreEqual("elf", profile.Heroes[1].RaceId);
            Assert.AreEqual(2, profile.PurchaseCount);
            Assert.AreEqual(before - V1Math.DirectedRecruitCost(15), profile.Purse);
        }

        [Test]
        public void TrainingBatch_StopsBeforeAClassChoice()
        {
            var profile = new ProfileState { ProfileId = "v11-train", Purse = 500, TavernSeed = 1, TavernReady = true };
            Assert.IsTrue(TavernBook.TryRecruitHero(profile));
            int gained = TavernBook.TryTrainBatch(profile, "h0", 40);
            Assert.AreEqual(34, gained);
            Assert.AreEqual(35, profile.Heroes[0].Level);
            Assert.AreEqual(string.Empty, profile.Heroes[0].ClassId);
            Assert.AreEqual(0, TavernBook.TryTrainBatch(profile, "h0", 5));
        }

        [Test]
        public void WavePay_MatchesTheBudget_AndWithholdsLeaksAndTheBossMargin()
        {
            int early = 0;
            for (int wave = 1; wave <= 3; wave++)
            {
                WavePay clear = V11Rules.PayWave(wave, 1d, true, false, new[] { 1, 1, 1, 1, 1 }, new[] { 1, 2, 3, 4, 5 }, new[] { true, true, true, true, true });
                Assert.AreEqual(V1Math.WaveGold(wave, 1d), clear.Paid);
                early += clear.Paid;
            }

            Assert.GreaterOrEqual(early, 15);
            var weights = new[] { 1, 1, 1 };
            var spawns = new[] { 3, 1, 2 };
            int[] shares = V11Rules.SplitLoot(10, weights, spawns);
            Assert.AreEqual(10, shares[0] + shares[1] + shares[2]);
            Assert.AreEqual(4, shares[1]);
            WavePay leaked = V11Rules.PayWave(1, 1d, false, false, new[] { 1 }, new[] { 1 }, new[] { false });
            Assert.AreEqual(0, leaked.Paid);
            Assert.AreEqual(0, V11Rules.PayWave(4, 1d, true, true, new[] { 1 }, new[] { 1 }, new[] { true }).Paid);
            WavePay boss = V11Rules.PayWave(100, 1.2d, true, false, new[] { 8 }, new[] { 1 }, new[] { true });
            WavePay bossDeadButLost = V11Rules.PayWave(100, 1.2d, false, false, new[] { 8 }, new[] { 1 }, new[] { true });
            Assert.Greater(boss.Paid, bossDeadButLost.Paid);
            Assert.AreEqual(boss.BossMargin, boss.Paid - bossDeadButLost.Paid - boss.VictoryBonus);
            Assert.AreEqual(0, V11Rules.EconomyBonus(3, 5));
            Assert.AreEqual(2, V11Rules.EconomyBonus(10, 5));
            Assert.AreEqual(0, V11Rules.EconomyBonus(0, 5));
        }

        [Test]
        public void PassivesTargetsAndTerrain_FollowTheTables()
        {
            Assert.AreEqual(0.08d, V11Rules.RacialDirect("dwarf", 1, "armored"), 0.0001d);
            Assert.AreEqual(0.12d, V11Rules.RacialDirect("dwarf", 20, "armored"), 0.0001d);
            Assert.AreEqual(0.10d, V11Rules.RacialDirect("elf", 20, "far"), 0.0001d);
            Assert.AreEqual(0d, V11Rules.RacialDirect("korax", 20, "armored"));
            Assert.IsTrue(V11Rules.RevealsHidden("korax"));
            Assert.AreEqual(2, V11Rules.GoblinGoldCap(1));
            Assert.AreEqual(4, V11Rules.GoblinGoldCap(20));
            Assert.AreEqual(0.35d, V11Rules.GroshakSplash(20), 0.0001d);
            Assert.AreEqual(0.08d, V11Rules.MasteryDirect(100, true), 0.0001d);
            Assert.AreEqual(0.03d, V11Rules.MasteryDirect(67, true), 0.0001d);
            Assert.AreEqual(0d, V11Rules.MasteryDirect(100, false));
            Assert.AreEqual(6d, V11Rules.ClericAuraRadius(100, 5.9d), 0.0001d);
            var options = new[]
            {
                new TargetOption { SpawnId = 2, Progress = 0.4d, Hp = 10d, Speed = 1d },
                new TargetOption { SpawnId = 1, Progress = 0.4d, Hp = 10d, Speed = 1d },
                new TargetOption { SpawnId = 3, Progress = 0.2d, Hp = 3d, Speed = 2d, Air = true }
            };
            Assert.AreEqual(1, V11Rules.PickTarget(AttackFocus.Front, options));
            Assert.AreEqual(2, V11Rules.PickTarget(AttackFocus.Air, options));
            Assert.AreEqual(1, V11Rules.PickTarget(AttackFocus.Armored, options));
            Assert.GreaterOrEqual(CountKind("pass", PedestalKind.Plain), 2);
            Assert.GreaterOrEqual(CountSpecial("forest"), 2);
            Assert.AreEqual(0.5d, V11Rules.TerrainRange(PedestalKind.Rise, false));
            Assert.AreEqual(0.3d, V11Rules.TerrainRange(PedestalKind.Forest, true));
            Assert.AreEqual(0d, V11Rules.TerrainRange(PedestalKind.Forest, false));
        }

        [Test]
        public void ItemOrigins_AreADisjointCover_OfOneHundred()
        {
            var seen = new bool[101];
            Count(V11Rules.Starters, ItemOrigin.Starter, seen);
            Count(V11Rules.Bosses, ItemOrigin.Boss, seen);
            Count(V11Rules.Challenges, ItemOrigin.Challenge, seen);
            Count(V11Rules.Secrets, ItemOrigin.Secret, seen);
            string[] stars = V11Rules.StarItems();
            Assert.AreEqual(30, stars.Length);
            for (int i = 0; i < stars.Length; i++)
            {
                ItemOrigin expect = i < 10 ? ItemOrigin.Stars5 : i < 20 ? ItemOrigin.Stars10 : ItemOrigin.Stars15;
                Assert.AreEqual(expect, V11Rules.OriginOf(stars[i]));
                Mark(stars[i], seen);
            }

            for (int n = 1; n <= 100; n++)
                Assert.IsTrue(seen[n], "I" + n.ToString("000"));
            Assert.AreEqual(ItemOrigin.Starter, V11Rules.OriginOf("I001"));
            Assert.AreEqual(ItemOrigin.Starter, V11Rules.OriginOf("blade"));
            Assert.AreEqual(ItemOrigin.Starter, V11Rules.OriginOf("I085"));
            Assert.AreEqual(30, V11Rules.EffectItems.Length);
            Assert.IsTrue(V11Rules.CanBuy("I001", 0, null, null));
            Assert.IsFalse(V11Rules.CanBuy("I009", 30, null, null));
            Assert.IsTrue(V11Rules.CanBuy("I009", 0, new[] { "I009" }, null));
            Assert.IsTrue(V11Rules.CanBuy("I017", 5, null, null));
            Assert.IsFalse(V11Rules.CanBuy("I100", 30, null, null));
            Assert.IsTrue(V11Rules.CanBuy("I100", 0, null, new[] { "I100" }));
        }

        [Test]
        public void BestiaryChallengesAndUniques_MatchTheContract()
        {
            Assert.AreEqual(18, V11Rules.Enemies.Length);
            Assert.AreEqual(11, V11Rules.EnemyIntroWave("pass", "stone_guard"));
            Assert.AreEqual(0, V11Rules.EnemyIntroWave("pass", "raider"));
            Assert.AreEqual("I011", V11Rules.ChallengeItem("small", "pass"));
            Assert.AreEqual("I098", V11Rules.ChallengeItem("perfect", "ridge"));
            Assert.AreEqual(250, V11Rules.ContractGold("six_hundred"));
            Assert.AreEqual("I088", V11Rules.SecretItem("legend"));
            Assert.IsTrue(V11Rules.UniqueStatsFit());
            Assert.AreEqual(2, V11Rules.SpeedCap(0));
            Assert.AreEqual(3, V11Rules.SpeedCap(5));
            Assert.AreEqual(4, V11Rules.SpeedCap(10));
            Assert.IsFalse(double.IsInfinity(V11Rules.EndlessHp(V11Rules.EndlessCap)));
            Assert.LessOrEqual(V11Rules.EndlessGold(500), 1.5d);
        }

        [Test]
        public void Save_MigratesAnOldProfile_WithoutChargingAgain()
        {
            const string old = "{\"schemaVersion\":1,\"profileId\":\"old\",\"purse\":40,\"tavernSeed\":3,\"tavernReady\":true,\"heroes\":[{\"id\":\"h0\",\"raceId\":\"elf\",\"level\":4,\"physicalBase\":7,\"physicalGrowth\":1,\"magicBase\":8,\"magicGrowth\":2}],\"items\":[{\"id\":\"i0\",\"offerId\":\"I009\"}]}";
            Assert.IsTrue(ProfileCodec.TryRead(old, out ProfileState profile, out ProfileReadKind kind, out string error), error);
            Assert.AreEqual(ProfileReadKind.Ok, kind);
            Assert.AreEqual(1, profile.PurchaseCount);
            Assert.AreEqual(40, profile.Purse);
            Assert.AreEqual(7, profile.Heroes[0].PhysicalBase);
            Assert.Contains("I009", profile.GrantedModels);
            string written = ProfileCodec.Write(profile);
            Assert.IsTrue(ProfileCodec.TryRead(written, out ProfileState again, out _, out error), error);
            Assert.AreEqual(1, again.PurchaseCount);
            Assert.AreEqual(40, again.Purse);
            Assert.AreEqual(V11Rules.ContentVersion, again.ContentVersion);
        }

        [Test]
        public void Presets_StoreSixUniqueHeroes_AndSpeedThreeStaysLockedByDefault()
        {
            var profile = new ProfileState { ProfileId = "preset", Purse = 5000, TavernSeed = 1, TavernReady = true };
            for (int i = 0; i < 7; i++)
            {
                profile.Purse = 5000;
                Assert.IsTrue(TavernBook.TryRecruitHero(profile));
            }

            Assert.IsTrue(TavernBook.TrySavePreset(profile, "Alba"));
            Assert.IsTrue(profile.Presets[0].StartsWith("Alba\t"));
            Assert.IsFalse(profile.Presets[0].Contains("h6"));
            var simulation = new BattleSimulation(
                new BattleRules(),
                new PathCourse(new[] { 0, 4 }, new[] { 0, 0 }),
                new SlotSpec[0],
                new UnitSpec[0],
                new EnemySpec[0],
                new WaveSpec[0],
                new string[0],
                10,
                20,
                1,
                "speed");
            Assert.IsFalse(simulation.TrySetSpeed(3).Accepted);
            simulation.SetSpeedCap(4);
            Assert.IsTrue(simulation.TrySetSpeed(4).Accepted);
            Assert.IsTrue(simulation.TrySetSpeed(1).Accepted);
        }

        static int CountKind(string route, PedestalKind kind)
        {
            int count = 0;
            for (int i = 0; i < 16; i++)
            {
                if (V11Rules.TerrainAt(route, i) == kind)
                    count++;
            }

            return count;
        }

        static int CountSpecial(string route)
        {
            int count = 0;
            for (int i = 0; i < 16; i++)
            {
                if (V11Rules.TerrainAt(route, i) != PedestalKind.Plain)
                    count++;
            }

            return count;
        }

        static void Count(string[] ids, ItemOrigin origin, bool[] seen)
        {
            for (int i = 0; i < ids.Length; i++)
            {
                Assert.AreEqual(origin, V11Rules.OriginOf(ids[i]));
                Mark(ids[i], seen);
            }
        }

        static void Mark(string id, bool[] seen)
        {
            int number = int.Parse(id.Substring(1));
            Assert.IsFalse(seen[number], id);
            seen[number] = true;
        }
    }
}
