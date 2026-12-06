using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Umbral.Application.BattleSession;
using Umbral.Application.Catalog;
using Umbral.Domain.Combat;

namespace Umbral.Tests.EditMode
{
    public sealed class Sprint1GoldenTests
    {
        [Test]
        public void P1_PlaceStarter_DecrementsGold()
        {
            BattleSimulation simulation = LoadSlice();
            string before = simulation.Digest();
            CommandResult result = simulation.TryPlace("defender", "p01");
            Assert.IsTrue(result.Accepted, result.Reason);
            Assert.AreEqual(165, simulation.Gold);
            Assert.AreEqual(1, simulation.DeployedCount);
            Assert.AreNotEqual(before, simulation.Digest());
            Assert.AreEqual(BattleEventKind.UnitPlaced, result.Events[0].Kind);
        }

        [Test]
        public void P2_RejectedPurchase_ChangesNothing()
        {
            BattleSimulation simulation = Arena(0, 20, 30d, 2d, 40d, 0.2d, 9, 1);
            string before = simulation.Digest();
            int gold = simulation.Gold;
            CommandResult result = simulation.TryPlace("striker", "s");
            Assert.IsFalse(result.Accepted);
            Assert.AreEqual(BattleReject.CannotAfford, result.Reason);
            Assert.AreEqual(gold, simulation.Gold);
            Assert.AreEqual(0, simulation.DeployedCount);
            Assert.AreEqual(before, simulation.Digest());
        }

        [Test]
        public void P3_Kill_RewardsOnce()
        {
            BattleSimulation simulation = Arena(gold: 100, gate: 20, damage: 30, range: 2d, enemyHp: 40, speed: 0.2d, reward: 9, leak: 1);
            Assert.IsTrue(simulation.TryPlace("striker", "s").Accepted);
            Assert.IsTrue(simulation.TryStartWave().Accepted);
            Run(simulation, 400);
            Assert.AreEqual(1, simulation.Kills);
            Assert.AreEqual(99, simulation.Gold);
            string after = simulation.Digest();
            Run(simulation, 40);
            Assert.AreEqual(1, simulation.Kills);
            Assert.AreEqual(99, simulation.Gold);
            Assert.AreEqual(after, simulation.Digest());
        }

        [Test]
        public void P4_Leak_SubtractsOnce()
        {
            BattleSimulation simulation = Arena(gold: 50, gate: 20, damage: 1, range: 0.1d, enemyHp: 500, speed: 10d, reward: 4, leak: 3);
            Assert.IsTrue(simulation.TryStartWave().Accepted);
            Run(simulation, 80);
            Assert.AreEqual(1, simulation.Leaks);
            Assert.AreEqual(17d, simulation.GateHp, 0.001d);
            Assert.AreEqual(0, simulation.Kills);
            string after = simulation.Digest();
            Run(simulation, 20);
            Assert.AreEqual(1, simulation.Leaks);
            Assert.AreEqual(17d, simulation.GateHp, 0.001d);
            Assert.AreEqual(after, simulation.Digest());
        }

        [Test]
        public void P5_FixtureEnd_IsVictory()
        {
            BattleSimulation simulation = LoadSlice();
            Assert.AreEqual(15, ProductionWaveCount(), "The fixture must not replace production waves.");
            Assert.IsTrue(simulation.TryPlace("defender", "p01").Accepted, "defender");
            Assert.IsTrue(simulation.TryPlace("archer", "p04").Accepted, "archer");
            Assert.IsTrue(simulation.TryPlace("runemage", "p08").Accepted, "runemage");
            for (int wave = 0; wave < 3; wave++)
            {
                Assert.IsTrue(simulation.TryStartWave().Accepted, "wave " + (wave + 1));
                RunUntil(simulation, BattlePhase.Preparing, BattlePhase.Victory, BattlePhase.Defeat, 8000);
                if (simulation.Phase == BattlePhase.Defeat)
                    Assert.Fail("Defeat on wave " + simulation.CurrentWaveNumber + " gate=" + simulation.GateHp + " " + simulation.Digest());
            }

            Assert.AreEqual(BattlePhase.Victory, simulation.Phase);
            Assert.Greater(simulation.GateHp, 0d);
            Assert.AreEqual(0, simulation.AliveCount);
            File.WriteAllText(Evidence("golden_p5.txt"), simulation.Digest());
        }

        [Test]
        public void P6_GateZero_IsDefeat()
        {
            BattleSimulation simulation = Arena(gold: 50, gate: 1, damage: 1, range: 0.1d, enemyHp: 80, speed: 10d, reward: 1, leak: 1);
            Assert.IsTrue(simulation.TryStartWave().Accepted);
            Run(simulation, 80);
            Assert.AreEqual(BattlePhase.Defeat, simulation.Phase);
            Assert.AreEqual(0d, simulation.GateHp, 0.001d);
            Assert.AreEqual(1, simulation.Leaks);
            CommandResult blocked = simulation.TryPlace("striker", "s");
            Assert.IsFalse(blocked.Accepted);
            Assert.AreEqual(BattleReject.Terminal, blocked.Reason);
        }

        [Test]
        public void P7_Speed_DoesNotChangeDigestAtTheSameTick()
        {
            BattleSimulation left = LoadSlice();
            BattleSimulation right = LoadSlice();
            Assert.IsTrue(left.TryPlace("defender", "p02").Accepted);
            Assert.IsTrue(right.TryPlace("defender", "p02").Accepted);
            Assert.IsTrue(left.TryStartWave().Accepted);
            Assert.IsTrue(right.TryStartWave().Accepted);
            Assert.IsTrue(right.TrySetSpeed(2).Accepted);
            Run(left, 50);
            Run(right, 50);
            Assert.AreEqual(left.Digest(), right.Digest());

            BattleSimulation timedA = LoadSlice();
            BattleSimulation timedB = LoadSlice();
            Assert.IsTrue(timedA.TryStartWave().Accepted);
            Assert.IsTrue(timedB.TryStartWave().Accepted);
            Assert.IsTrue(timedB.TrySetSpeed(2).Accepted);
            var clockA = new BattleClock();
            var clockB = new BattleClock();
            clockA.Advance(timedA, 1d, 100);
            clockB.Advance(timedB, 0.5d, 100);
            Assert.AreEqual(timedA.TickCount, timedB.TickCount);
            Assert.AreEqual(timedA.Digest(), timedB.Digest());
        }

        [Test]
        public void P8_Pause_FreezesTick()
        {
            BattleSimulation simulation = LoadSlice();
            Assert.IsTrue(simulation.TryStartWave().Accepted);
            Run(simulation, 5);
            Assert.IsTrue(simulation.TryTogglePause().Accepted);
            int tick = simulation.TickCount;
            string digest = simulation.Digest();
            simulation.Tick();
            new BattleClock().Advance(simulation, 1d, 40);
            Assert.AreEqual(tick, simulation.TickCount);
            Assert.AreEqual(digest, simulation.Digest());
            Assert.IsTrue(simulation.TryTogglePause().Accepted);
            simulation.Tick();
            Assert.AreEqual(tick + 1, simulation.TickCount);
        }

        static void Run(BattleSimulation simulation, int ticks)
        {
            for (int i = 0; i < ticks && simulation.Phase != BattlePhase.Victory && simulation.Phase != BattlePhase.Defeat; i++)
                simulation.Tick();
        }

        static void RunUntil(BattleSimulation simulation, BattlePhase preparing, BattlePhase victory, BattlePhase defeat, int maxTicks)
        {
            for (int i = 0; i < maxTicks; i++)
            {
                if (simulation.Phase == preparing || simulation.Phase == victory || simulation.Phase == defeat)
                    return;
                simulation.Tick();
            }
        }

        static int ProductionWaveCount()
        {
            CatalogDocument document = LoadCatalog();
            for (int i = 0; i < document.Routes.Count; i++)
            {
                if (document.Routes[i].Id == "pass")
                    return document.Routes[i].Waves.Count;
            }

            return 0;
        }

        static BattleSimulation LoadSlice()
        {
            CatalogDocument document = LoadCatalog();
            string fixturePath = Path.Combine(DataDirectory(), "fixtures", "pass_s1.json");
            Assert.IsTrue(SliceFixtureLoader.TryRead(File.ReadAllText(fixturePath), out string routeId, out List<WaveDefinition> waves, out string error), error);
            Assert.AreEqual("pass", routeId);
            Assert.AreEqual(3, waves.Count);
            return BattleCatalog.Create(document, routeId, waves, new[] { "defender", "archer", "runemage" }, null, 1, "golden");
        }

        static CatalogDocument LoadCatalog()
        {
            bool loaded = CatalogLoader.TryLoad(new FileContentSource(DataDirectory()), out CatalogDocument document, out string error);
            Assert.IsTrue(loaded, error);
            return document;
        }

        static string DataDirectory()
        {
            return Path.Combine(UnityEngine.Application.dataPath, "Umbral/Resources/Umbral/Data");
        }

        static string Evidence(string name)
        {
            string directory = Path.Combine(Directory.GetParent(UnityEngine.Application.dataPath).FullName, "Docs/QA/S1");
            Directory.CreateDirectory(directory);
            return Path.Combine(directory, name);
        }

        static BattleSimulation Arena(int gold, int gate, double damage, double range, double enemyHp, double speed, int reward, int leak)
        {
            var rules = new BattleRules { MaxDeployed = 8, TickHz = 20 };
            var path = new PathCourse(new[] { 0, 8 }, new[] { 0, 0 });
            var slots = new[] { new SlotSpec { Id = "s", X = 1, Y = 1 } };
            var units = new[]
            {
                new UnitSpec
                {
                    Id = "striker",
                    DeployCost = 10,
                    Damage = damage,
                    IntervalSeconds = 0.5d,
                    RangeTiles = range,
                    DamageKind = DamageKind.Physical,
                    Effect = UnitEffect.None
                }
            };
            var enemies = new[]
            {
                new EnemySpec
                {
                    Id = "dummy",
                    Hp = enemyHp,
                    SpeedTilesPerSecond = speed,
                    GoldReward = reward,
                    LeakDamage = leak
                }
            };
            var waves = new[]
            {
                new WaveSpec
                {
                    Number = 1,
                    HpMultiplier = 1d,
                    ClearGold = 0,
                    Groups = new[]
                    {
                        new SpawnGroupSpec { EnemyId = "dummy", Count = 1, IntervalSeconds = 1d, StartSeconds = 0d }
                    }
                }
            };
            var simulation = new BattleSimulation(rules, path, slots, units, enemies, waves, new[] { "striker" }, gold, gate, 1, "arena");
            return simulation;
        }
    }
}
