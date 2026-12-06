using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using NUnit.Framework;
using Umbral.Application.BattleSession;
using Umbral.Application.Catalog;
using Umbral.Domain.Combat;
using UnityEngine.Profiling;

namespace Umbral.Tests.EditMode
{
    public sealed class Sprint5BalanceTests
    {
        const int GoldenSeed = 1;

        [Test]
        public void GoldenSeed_RepeatsOneHundredTimes()
        {
            string first = string.Empty;
            for (int run = 0; run < 100; run++)
            {
                BattleSimulation simulation = LoadSlice();
                Assert.AreEqual(GoldenSeed, simulation.Seed);
                Assert.IsTrue(simulation.TryPlace("defender", "p01").Accepted);
                Assert.IsTrue(simulation.TryPlace("archer", "p04").Accepted);
                Assert.IsTrue(simulation.TryPlace("runemage", "p08").Accepted);
                for (int wave = 0; wave < 3; wave++)
                {
                    Assert.IsTrue(simulation.TryStartWave().Accepted);
                    int guard = 0;
                    while (simulation.Phase == BattlePhase.Running && guard < 5000)
                    {
                        simulation.Tick();
                        guard++;
                    }
                }

                Assert.AreEqual(BattlePhase.Victory, simulation.Phase, "run " + run);
                string digest = simulation.Digest();
                if (run == 0)
                    first = digest;
                else
                    Assert.AreEqual(first, digest, "run " + run);
            }

            File.WriteAllText(Evidence("golden.txt"), "seed=" + GoldenSeed + "\nruns=100\ndigest=" + first + "\n");
        }

        [Test]
        public void ThreeRoutes_ReportPolicies_WithoutPretendingAPlaytest()
        {
            CatalogDocument document = LoadCatalog();
            Assert.AreEqual(12, document.Units.Count);
            Assert.AreEqual(7, document.Enemies.Count);
            int waves = 0;
            for (int i = 0; i < document.Routes.Count; i++)
                waves += document.Routes[i].Waves.Count;
            Assert.AreEqual(45, waves);

            var lines = new StringBuilder();
            lines.AppendLine("simulated=true playtest=false seed=" + GoldenSeed);
            lines.AppendLine("units=12 enemies=7 waves=45");
            string[] routes = { "pass", "forest", "ridge" };
            string[] names = { "upgrade-first", "hold-rank1" };
            int passWins = 0;
            for (int r = 0; r < routes.Length; r++)
            {
                for (int p = 0; p < names.Length; p++)
                {
                    bool upgrade = p == 0;
                    RouteResult result = RunRoute(document, routes[r], upgrade);
                    lines.AppendLine(result.Line);
                    if (routes[r] == "pass" && upgrade && result.Victory)
                        passWins++;
                }
            }

            lines.AppendLine("note=Las tasas son de esta política automática. No son un playtest.");
            File.WriteAllText(Evidence("coverage.txt"), lines.ToString());
            Assert.AreEqual(1, passWins, lines.ToString());
        }

        [Test]
        public void Stress_OneHundredEightyAlive_StaysInsideTheFrameBudget()
        {
            var rules = new BattleRules { MaxDeployed = 8, TickHz = 20, MaxBattleTier = 3 };
            var xs = new int[41];
            var ys = new int[41];
            for (int i = 0; i < xs.Length; i++)
                xs[i] = i;
            var path = new PathCourse(xs, ys);
            var enemies = new[]
            {
                new EnemySpec
                {
                    Id = "raider",
                    Hp = 48d,
                    SpeedTilesPerSecond = 0.05d,
                    GoldReward = 1,
                    LeakDamage = 1
                }
            };
            var waves = new[]
            {
                new WaveSpec
                {
                    Number = 1,
                    HpMultiplier = 1d,
                    Groups = new[]
                    {
                        new SpawnGroupSpec { EnemyId = "raider", Count = 180, IntervalSeconds = 0d, StartSeconds = 0d }
                    }
                }
            };
            var simulation = new BattleSimulation(
                rules, path, new SlotSpec[0], new UnitSpec[0], enemies, waves, new[] { "defender" },
                0, 20d, GoldenSeed, "stress");
            Assert.IsTrue(simulation.TryStartWave().Accepted);
            simulation.Tick();
            Assert.AreEqual(180, simulation.AliveCount);
            Assert.AreEqual(180, simulation.Leaks + simulation.AliveCount + simulation.Kills);

            long memoryBefore = Profiler.GetMonoUsedSizeLong();
            var samples = new double[200];
            for (int i = 0; i < samples.Length; i++)
            {
                var watch = Stopwatch.StartNew();
                simulation.Tick();
                watch.Stop();
                samples[i] = watch.Elapsed.TotalMilliseconds;
                Assert.LessOrEqual(simulation.AliveCount, 180);
            }

            Array.Sort(samples);
            double p95 = samples[(int)Math.Ceiling(0.95d * samples.Length) - 1];
            long memoryAfter = Profiler.GetMonoUsedSizeLong();
            var report = new StringBuilder();
            report.AppendLine("alive=180 ticks=200");
            report.AppendLine("p95_ms=" + p95.ToString("0.###", CultureInfo.InvariantCulture));
            report.AppendLine("max_ms=" + samples[samples.Length - 1].ToString("0.###", CultureInfo.InvariantCulture));
            report.AppendLine("mono_before=" + memoryBefore);
            report.AppendLine("mono_after=" + memoryAfter);
            report.AppendLine("budget_ms=16");
            File.WriteAllText(Evidence("stress.txt"), report.ToString());
            Assert.Less(p95, 16d, report.ToString());
            Assert.AreEqual(0, simulation.Leaks);
        }

        struct RouteResult
        {
            public string Line;
            public bool Victory;
        }

        static RouteResult RunRoute(CatalogDocument document, string routeId, bool upgrade)
        {
            RouteDefinition route = null;
            for (int i = 0; i < document.Routes.Count; i++)
            {
                if (document.Routes[i].Id == routeId)
                    route = document.Routes[i];
            }

            Assert.IsNotNull(route, routeId);
            Assert.AreEqual(15, route.Waves.Count, routeId);
            BattleSimulation simulation = BattleCatalog.Create(
                document,
                routeId,
                route.Waves,
                new[] { "defender", "archer", "runemage" },
                null,
                GoldenSeed,
                routeId + (upgrade ? "-upgrade" : "-hold"),
                0);
            Assert.IsTrue(simulation.TryPlace("defender", "p01").Accepted, routeId);
            Assert.IsTrue(simulation.TryPlace("archer", "p04").Accepted, routeId);
            Assert.IsTrue(simulation.TryPlace("runemage", "p08").Accepted, routeId);
            var leaks = new Dictionary<string, int>();
            int guard = 0;
            while (simulation.Phase != BattlePhase.Victory && simulation.Phase != BattlePhase.Defeat && guard < 80000)
            {
                if (simulation.Phase == BattlePhase.Preparing)
                {
                    if (upgrade)
                        Upgrade(simulation);
                    if (!simulation.CanStartWave || !simulation.TryStartWave().Accepted)
                        break;
                }
                else
                {
                    simulation.Tick();
                }

                CountLeaks(simulation.ConsumeEvents(), leaks);
                guard++;
            }

            CountLeaks(simulation.ConsumeEvents(), leaks);
            var reasons = new StringBuilder();
            foreach (KeyValuePair<string, int> pair in leaks)
            {
                if (reasons.Length > 0)
                    reasons.Append(',');
                reasons.Append(pair.Key).Append('=').Append(pair.Value.ToString(CultureInfo.InvariantCulture));
            }

            bool victory = simulation.Phase == BattlePhase.Victory;
            string line = "route=" + routeId
                + " policy=" + (upgrade ? "upgrade-first" : "hold-rank1")
                + " phase=" + simulation.Phase
                + " wave=" + simulation.CurrentWaveNumber
                + " leaks=" + simulation.Leaks
                + " kills=" + simulation.Kills
                + " gate=" + simulation.GateHp.ToString("0.###", CultureInfo.InvariantCulture)
                + " by=" + reasons;
            return new RouteResult { Line = line, Victory = victory };
        }

        static void CountLeaks(BattleEvent[] events, Dictionary<string, int> leaks)
        {
            if (events == null)
                return;
            for (int i = 0; i < events.Length; i++)
            {
                if (events[i].Kind != BattleEventKind.Leaked)
                    continue;
                string id = string.IsNullOrEmpty(events[i].Token) ? "?" : events[i].Token;
                leaks.TryGetValue(id, out int count);
                leaks[id] = count + 1;
            }
        }

        static void Upgrade(BattleSimulation simulation)
        {
            string[] order = { "archer", "runemage", "defender" };
            for (int pass = 0; pass < 6; pass++)
            {
                bool bought = false;
                UnitView[] units = simulation.CopyUnits();
                for (int i = 0; i < order.Length; i++)
                {
                    for (int u = 0; u < units.Length; u++)
                    {
                        if (units[u].UnitId != order[i] || !units[u].CanUpgrade)
                            continue;
                        if (simulation.Gold < simulation.UpgradeCostOf(units[u].EntityId))
                            continue;
                        if (simulation.TryUpgrade(units[u].EntityId).Accepted)
                            bought = true;
                    }
                }

                if (!bought)
                    return;
            }
        }

        static BattleSimulation LoadSlice()
        {
            CatalogDocument document = LoadCatalog();
            string fixturePath = Path.Combine(DataDirectory(), "fixtures", "pass_s1.json");
            Assert.IsTrue(SliceFixtureLoader.TryRead(File.ReadAllText(fixturePath), out string routeId, out List<WaveDefinition> waves, out string error), error);
            return BattleCatalog.Create(document, routeId, waves, new[] { "defender", "archer", "runemage" }, null, GoldenSeed, "golden-100");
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
            string directory = Path.Combine(Directory.GetParent(UnityEngine.Application.dataPath).FullName, "Docs/QA/S5");
            Directory.CreateDirectory(directory);
            return Path.Combine(directory, name);
        }
    }
}
