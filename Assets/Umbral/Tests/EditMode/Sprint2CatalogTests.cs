using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using NUnit.Framework;
using Umbral.Application.BattleSession;
using Umbral.Application.Catalog;
using Umbral.Domain.Combat;

namespace Umbral.Tests.EditMode
{
    public sealed class Sprint2CatalogTests
    {
        [Test]
        public void Catalog_ProfilesRoutesAndSprites_Resolve()
        {
            CatalogDocument document = LoadCatalog();
            Assert.AreEqual(12, document.Units.Count);
            Assert.AreEqual(7, document.Enemies.Count);
            Assert.AreEqual(3, document.Routes.Count);

            var enemyIds = new HashSet<string>();
            var bosses = new HashSet<string>();
            bool starterHitsAir = false;
            for (int i = 0; i < document.Enemies.Count; i++)
            {
                enemyIds.Add(document.Enemies[i].Id);
                if (document.Enemies[i].Hp >= 600d)
                    bosses.Add(document.Enemies[i].Id);
            }

            string art = Path.Combine(ProjectRoot(), "Assets/Umbral/Art");
            for (int i = 0; i < document.Units.Count; i++)
            {
                UnitDefinition unit = document.Units[i];
                Assert.IsTrue(File.Exists(Path.Combine(art, "Units", unit.Sprite + ".png")), unit.Id);
                if (unit.UnlockAfterRoute == 0 && unit.TargetsAir)
                    starterHitsAir = true;
            }

            for (int i = 0; i < document.Enemies.Count; i++)
            {
                EnemyDefinition enemy = document.Enemies[i];
                Assert.IsTrue(File.Exists(Path.Combine(art, "Enemies", enemy.Sprite + ".png")), enemy.Id);
            }

            Assert.IsTrue(starterHitsAir, "A locked unit must not be required to hit air.");
            Assert.GreaterOrEqual(bosses.Count, 2);

            for (int r = 0; r < document.Routes.Count; r++)
            {
                RouteDefinition route = document.Routes[r];
                Assert.AreEqual(15, route.Waves.Count, route.Id);
                for (int w = 0; w < route.Waves.Count; w++)
                {
                    WaveDefinition wave = route.Waves[w];
                    Assert.AreEqual(w + 1, wave.Number, route.Id);
                    bool bossWave = wave.Number == 10 || wave.Number == 15;
                    bool hasBoss = false;
                    for (int g = 0; g < wave.Groups.Count; g++)
                    {
                        string id = wave.Groups[g].EnemyId;
                        Assert.IsTrue(enemyIds.Contains(id), route.Id + " wave " + wave.Number + " " + id);
                        if (bosses.Contains(id))
                            hasBoss = true;
                    }

                    if (bossWave)
                        Assert.IsTrue(hasBoss, route.Id + " wave " + wave.Number);
                }
            }

            CatalogReport report = CatalogValidator.Validate(document, Presence());
            Assert.IsTrue(report.IsValid, string.Join("\n", report.Errors));
        }

        [Test]
        public void LockedProfile_OpensOnlyAfterItsRoute()
        {
            CatalogDocument document = LoadCatalog();
            Assert.Throws<InvalidOperationException>(() =>
                BattleCatalog.Create(document, "pass", One("raider"), new[] { "groshak" }, null, 1, "locked", 0));

            BattleSimulation opened = BattleCatalog.Create(
                document, "pass", One("raider"), new[] { "groshak" }, null, 1, "opened", 1);
            Assert.IsTrue(opened.TryPlace("groshak", "p01").Accepted);
        }

        [Test]
        public void EveryProfile_Places_AndSupportsDoNotUpgrade()
        {
            CatalogDocument document = LoadCatalog();
            for (int i = 0; i < document.Units.Count; i++)
            {
                UnitDefinition unit = document.Units[i];
                BattleSimulation simulation = BattleCatalog.Create(
                    document,
                    "pass",
                    One("raider"),
                    new[] { unit.Id },
                    null,
                    1,
                    unit.Id,
                    unit.UnlockAfterRoute);
                Assert.IsTrue(simulation.TryPlace(unit.Id, "p01").Accepted, unit.Id);
                if (unit.Effect == "hasteAura" || unit.Effect == "damageAura")
                {
                    int entity = simulation.CopyUnits()[0].EntityId;
                    CommandResult upgrade = simulation.TryUpgrade(entity);
                    Assert.IsFalse(upgrade.Accepted, unit.Id);
                    Assert.AreEqual(BattleReject.SupportNoUpgrade, upgrade.Reason);
                }
            }
        }

        [Test]
        public void Damage_AppliesTierRankAndResist()
        {
            Assert.AreEqual(9.9d, FirstHit("defender", "armored", rank: 1, upgrade: false), 0.0001d);
            Assert.AreEqual(10.494d, FirstHit("defender", "armored", rank: 3, upgrade: false), 0.0001d);
            Assert.AreEqual(14.85d, FirstHit("defender", "armored", rank: 1, upgrade: true), 0.0001d);
            Assert.AreEqual(12.1d, FirstHit("runemage", "wraith", rank: 1, upgrade: false), 0.0001d);
        }

        [Test]
        public void Cooldown_WaitsTheInterval_AndDoesNotBank()
        {
            BattleSimulation simulation = BattleCatalog.Create(
                LoadCatalog(), "pass", One("raider"), new[] { "archer" }, null, 1, "cool", 0);
            Assert.IsTrue(simulation.TryPlace("archer", "p04").Accepted);
            Assert.IsTrue(simulation.TryStartWave().Accepted);
            List<int> shots = ShotTicks(simulation, 400);
            Assert.GreaterOrEqual(shots.Count, 2);
            Assert.AreEqual(14, shots[1] - shots[0]);

            BattleSimulation waiting = BattleCatalog.Create(
                LoadCatalog(), "pass", One("raider"), new[] { "defender" }, null, 1, "bank", 0);
            Assert.IsTrue(waiting.TryPlace("defender", "p07").Accepted);
            Assert.IsTrue(waiting.TryStartWave().Accepted);
            for (int i = 0; i < 80; i++)
            {
                waiting.Tick();
                Assert.AreEqual(0, Count(waiting.ConsumeEvents(), BattleEventKind.Attacked));
            }

            List<int> defenderShots = ShotTicks(waiting, 800);
            Assert.GreaterOrEqual(defenderShots.Count, 2);
            Assert.Greater(defenderShots[0], 22);
            Assert.AreEqual(22, defenderShots[1] - defenderShots[0]);
        }

        [Test]
        public void Priority_ChoosesFirstLastStrongestNearest_AndLowestId()
        {
            Assert.AreEqual("lead", SecondTarget(TargetPriority.First));
            Assert.AreEqual("rear", SecondTarget(TargetPriority.Last));
            Assert.AreEqual("mid", SecondTarget(TargetPriority.Strongest));
            Assert.AreEqual("mid", SecondTarget(TargetPriority.Nearest));

            BattleSimulation tied = Lane(
                TargetPriority.First,
                new[] { Foe("a", 100d, 1d), Foe("b", 100d, 1d) });
            tied.Tick();
            BattleEvent[] events = tied.ConsumeEvents();
            int firstSpawn = int.MaxValue;
            int attacked = -1;
            for (int i = 0; i < events.Length; i++)
            {
                if (events[i].Kind == BattleEventKind.Spawned && events[i].EntityId < firstSpawn)
                    firstSpawn = events[i].EntityId;
                if (events[i].Kind == BattleEventKind.Attacked)
                    attacked = events[i].OtherId;
            }

            Assert.AreEqual(firstSpawn, attacked);
        }

        [Test]
        public void Splash_HitsTheNeighbor_Once_AndNotTheFarEnemy()
        {
            var wave = new WaveDefinition
            {
                Number = 1,
                HpMultiplier = 1d,
                ClearGold = 0d,
                Groups = new List<WaveGroupDefinition>
                {
                    new WaveGroupDefinition { EnemyId = "raider", Count = 1, IntervalSeconds = 1d, StartSeconds = 0d },
                    new WaveGroupDefinition { EnemyId = "raider", Count = 1, IntervalSeconds = 1d, StartSeconds = 0.2d },
                    new WaveGroupDefinition { EnemyId = "raider", Count = 1, IntervalSeconds = 1d, StartSeconds = 1d }
                }
            };
            BattleSimulation simulation = BattleCatalog.Create(
                LoadCatalog(), "pass", new[] { wave }, new[] { "runemage" }, null, 1, "splash", 0);
            Assert.IsTrue(simulation.TryPlace("runemage", "p01").Accepted);
            Assert.IsTrue(simulation.TryStartWave().Accepted);

            bool sawPair = false;
            for (int i = 0; i < 80 && !sawPair; i++)
            {
                EnemyView[] before = simulation.CopyEnemies();
                simulation.Tick();
                if (before.Length < 3)
                    continue;
                BattleEvent[] events = simulation.ConsumeEvents();
                var damaged = new HashSet<int>();
                for (int e = 0; e < events.Length; e++)
                {
                    if (events[e].Kind != BattleEventKind.Damaged)
                        continue;
                    Assert.IsTrue(damaged.Add(events[e].EntityId), "Splash must not hit the primary twice.");
                }

                if (damaged.Count != 2)
                    continue;
                int rear = before[0].EntityId;
                for (int n = 1; n < before.Length; n++)
                {
                    if (before[n].Distance < DistanceOf(before, rear))
                        rear = before[n].EntityId;
                }

                if (damaged.Contains(rear))
                    continue;
                sawPair = true;
            }

            Assert.IsTrue(sawPair, "The splash pair never formed.");
        }

        [Test]
        public void Slow_KeepsTheStrongerFraction_AndCaps()
        {
            BattleSimulation catalog = BattleCatalog.Create(
                LoadCatalog(), "pass", One("raider"), new[] { "alchemist" }, null, 1, "slow", 1);
            Assert.IsTrue(catalog.TryPlace("alchemist", "p01").Accepted);
            Assert.IsTrue(catalog.TryStartWave().Accepted);
            int seen = 0;
            for (int i = 0; i < 80 && seen == 0; i++)
            {
                catalog.Tick();
                catalog.ConsumeEvents();
                seen = SlowMilli(catalog.Digest());
            }

            Assert.AreEqual(350, seen);

            BattleSimulation stacked = Lane(
                TargetPriority.First,
                new[] { Foe("raider", 400d, 0.2d) },
                new[]
                {
                    SlowUnit("weak", 0.25d, 0.2d),
                    SlowUnit("strong", 0.40d, 2d)
                });
            stacked.Tick();
            Assert.AreEqual(400, SlowMilli(stacked.Digest()));
            for (int i = 0; i < 6; i++)
                stacked.Tick();
            Assert.AreEqual(400, SlowMilli(stacked.Digest()));

            BattleSimulation capped = Lane(
                TargetPriority.First,
                new[] { Foe("raider", 400d, 0.2d) },
                new[] { SlowUnit("cap", 0.80d, 1d) });
            capped.Tick();
            Assert.AreEqual(500, SlowMilli(capped.Digest()));
        }

        [Test]
        public void Auras_HastenAndEmpower_WithoutStackingPastTheCap()
        {
            List<int> plain = ShotTicks(Archer(false), 400);
            List<int> hasted = ShotTicks(Archer(true), 400);
            Assert.GreaterOrEqual(plain.Count, 2);
            Assert.GreaterOrEqual(hasted.Count, 2);
            Assert.AreEqual(14, plain[1] - plain[0]);
            Assert.AreEqual(12, hasted[1] - hasted[0]);
            Assert.AreEqual(21.24d, FirstHit("defender", "raider", rank: 1, upgrade: false, aura: true), 0.0001d);

            BattleSimulation capped = AuraLane(0.40d, 0.40d);
            capped.Tick();
            Assert.AreEqual(12.5d, DamagedAmount(capped.ConsumeEvents()), 0.0001d);

            BattleSimulation highest = AuraLane(0.10d, 0.20d);
            highest.Tick();
            Assert.AreEqual(12d, DamagedAmount(highest.ConsumeEvents()), 0.0001d);
        }

        [Test]
        public void AntiAir_GroundUnitMissesHarpy_ArcherDoesNot()
        {
            BattleSimulation ground = Fight("defender", "harpy", 0);
            Run(ground, 800);
            Assert.AreEqual(0, ground.Kills);
            Assert.AreEqual(1, ground.Leaks);
            Assert.AreEqual(19d, ground.GateHp, 0.001d);

            BattleSimulation air = Fight("archer", "harpy", 0);
            Run(air, 800);
            Assert.AreEqual(1, air.Kills);
            Assert.AreEqual(0, air.Leaks);
        }

        [Test]
        public void Boss_LeakDamageEndsTheGate()
        {
            CatalogDocument document = LoadCatalog();
            EnemyDefinition chieftain = FindEnemy(document, "chieftain");
            EnemyDefinition siege = FindEnemy(document, "siege");
            Assert.GreaterOrEqual(chieftain.Hp, 600d);
            Assert.AreEqual(5d, chieftain.LeakDamage, 0.001d);
            Assert.GreaterOrEqual(siege.Hp, 600d);

            var rules = new BattleRules { MaxDeployed = 4 };
            var path = new PathCourse(new[] { 0, 8 }, new[] { 0, 0 });
            var enemies = new[]
            {
                new EnemySpec
                {
                    Id = "chieftain",
                    Hp = chieftain.Hp,
                    SpeedTilesPerSecond = 4d,
                    LeakDamage = (int)chieftain.LeakDamage
                }
            };
            var waves = new[]
            {
                new WaveSpec
                {
                    Number = 10,
                    HpMultiplier = 1d,
                    Groups = new[]
                    {
                        new SpawnGroupSpec { EnemyId = "chieftain", Count = 1, IntervalSeconds = 1d, StartSeconds = 0d }
                    }
                }
            };
            var simulation = new BattleSimulation(
                rules, path, new SlotSpec[0], new UnitSpec[0], enemies, waves, new[] { "defender" },
                0, (int)chieftain.LeakDamage, 1, "boss");
            Assert.IsTrue(simulation.TryStartWave().Accepted);
            Run(simulation, 200);
            Assert.AreEqual(BattlePhase.Defeat, simulation.Phase);
            Assert.AreEqual(0d, simulation.GateHp, 0.001d);
            Assert.AreEqual(1, simulation.Leaks);
            Assert.AreEqual(0, simulation.Kills);
        }

        [Test]
        public void Pass_Rank1Starters_CanWin()
        {
            CatalogDocument document = LoadCatalog();
            RouteDefinition route = FindRoute(document, "pass");
            var lines = new StringBuilder();
            lines.AppendLine("route=pass starters=defender,archer,runemage rank=1 seed=1");
            bool won = false;
            string winner = null;
            var policies = Policies();
            for (int i = 0; i < policies.Length; i++)
            {
                Policy policy = policies[i];
                BattleSimulation simulation = BattleCatalog.Create(
                    document, "pass", route.Waves, new[] { "defender", "archer", "runemage" }, null, 1, policy.Name, 0);
                Place(simulation, "defender", policy.Defender);
                Place(simulation, "archer", policy.Archer);
                Place(simulation, "runemage", policy.Mage);
                SetArcher(simulation, policy.ArcherPriority);
                int guard = 0;
                int markedWave = 0;
                var waves = new StringBuilder();
                while (simulation.Phase != BattlePhase.Victory && simulation.Phase != BattlePhase.Defeat && guard < 80000)
                {
                    if (simulation.Phase == BattlePhase.Preparing)
                    {
                        if (simulation.CurrentWaveNumber > markedWave)
                        {
                            markedWave = simulation.CurrentWaveNumber;
                            waves.Append(" w").Append(markedWave.ToString(CultureInfo.InvariantCulture))
                                .Append(":g").Append(simulation.GateHp.ToString("0", CultureInfo.InvariantCulture))
                                .Append("/l").Append(simulation.Leaks.ToString(CultureInfo.InvariantCulture));
                        }

                        if (policy.UpgradeArcher || policy.UpgradeAll)
                            Upgrade(simulation, policy.UpgradeAll);
                        if (!simulation.CanStartWave || !simulation.TryStartWave().Accepted)
                            break;
                    }
                    else
                    {
                        simulation.Tick();
                    }

                    guard++;
                }

                if (simulation.Phase == BattlePhase.Victory && simulation.CurrentWaveNumber > markedWave)
                {
                    waves.Append(" w").Append(simulation.CurrentWaveNumber.ToString(CultureInfo.InvariantCulture))
                        .Append(":g").Append(simulation.GateHp.ToString("0", CultureInfo.InvariantCulture))
                        .Append("/l").Append(simulation.Leaks.ToString(CultureInfo.InvariantCulture));
                }

                var tiers = new StringBuilder();
                UnitView[] units = simulation.CopyUnits();
                for (int u = 0; u < units.Length; u++)
                    tiers.Append(units[u].UnitId).Append("t").Append(units[u].Tier).Append(' ');

                string row = policy.Name
                    + " phase=" + simulation.Phase
                    + " wave=" + simulation.CurrentWaveNumber
                    + " leaks=" + simulation.Leaks
                    + " kills=" + simulation.Kills
                    + " gate=" + simulation.GateHp.ToString("0.###", CultureInfo.InvariantCulture)
                    + " gold=" + simulation.Gold
                    + " ticks=" + simulation.TickCount
                    + " " + tiers.ToString().Trim()
                    + waves;
                lines.AppendLine(row);
                if (simulation.Phase == BattlePhase.Victory)
                {
                    won = true;
                    if (winner == null)
                        winner = row;
                }
            }

            if (winner != null)
                lines.AppendLine("winner=" + winner);
            File.WriteAllText(Evidence("balance.txt"), lines.ToString());
            Assert.IsTrue(won, lines.ToString());
        }

        struct Policy
        {
            public string Name;
            public string Defender;
            public string Archer;
            public string Mage;
            public TargetPriority ArcherPriority;
            public bool UpgradeAll;
            public bool UpgradeArcher;
        }

        static Policy[] Policies()
        {
            return new[]
            {
                P("s1-hold", "p01", "p04", "p08", TargetPriority.First, false, false),
                P("s1-upgrade", "p01", "p04", "p08", TargetPriority.First, true, true),
                P("bend-last", "p02", "p04", "p07", TargetPriority.Last, true, true),
                P("top-nearest", "p01", "p05", "p08", TargetPriority.Nearest, true, true),
                P("mid-strong", "p03", "p04", "p06", TargetPriority.Strongest, true, true),
                P("archer-focus", "p02", "p10", "p08", TargetPriority.First, false, true),
                P("gate-last", "p01", "p04", "p10", TargetPriority.Last, true, true),
                P("early-nearest", "p09", "p04", "p07", TargetPriority.Nearest, true, true)
            };
        }

        static Policy P(string name, string defender, string archer, string mage, TargetPriority priority, bool all, bool archerOnly)
        {
            return new Policy
            {
                Name = name,
                Defender = defender,
                Archer = archer,
                Mage = mage,
                ArcherPriority = priority,
                UpgradeAll = all,
                UpgradeArcher = archerOnly
            };
        }

        static void Place(BattleSimulation simulation, string unit, string slot)
        {
            CommandResult result = simulation.TryPlace(unit, slot);
            Assert.IsTrue(result.Accepted, unit + " " + slot + " " + result.Reason);
        }

        static void SetArcher(BattleSimulation simulation, TargetPriority priority)
        {
            if (priority == TargetPriority.First)
                return;
            UnitView[] units = simulation.CopyUnits();
            for (int i = 0; i < units.Length; i++)
            {
                if (units[i].UnitId == "archer")
                    Assert.IsTrue(simulation.TrySetPriority(units[i].EntityId, priority).Accepted);
            }
        }

        static void Upgrade(BattleSimulation simulation, bool all)
        {
            string[] order = all
                ? new[] { "archer", "runemage", "defender" }
                : new[] { "archer" };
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

        static double FirstHit(string unit, string enemy, int rank, bool upgrade, bool aura = false)
        {
            var roster = aura ? new[] { unit, "cleric" } : new[] { unit };
            BattleSimulation simulation = BattleCatalog.Create(
                LoadCatalog(), "pass", One(enemy), roster, null, 1, "hit", aura ? 2 : 0);
            string slot = unit == "runemage" ? "p01" : "p04";
            simulation.SetRank(unit, rank);
            Assert.IsTrue(simulation.TryPlace(unit, slot).Accepted, unit);
            if (aura)
                Assert.IsTrue(simulation.TryPlace("cleric", "p03").Accepted);
            if (upgrade)
            {
                int entity = simulation.CopyUnits()[0].EntityId;
                Assert.IsTrue(simulation.TryUpgrade(entity).Accepted);
            }

            Assert.IsTrue(simulation.TryStartWave().Accepted);
            for (int i = 0; i < 600; i++)
            {
                simulation.Tick();
                BattleEvent[] events = simulation.ConsumeEvents();
                for (int e = 0; e < events.Length; e++)
                {
                    if (events[e].Kind == BattleEventKind.Damaged && events[e].Token == enemy)
                        return events[e].Amount;
                }
            }

            Assert.Fail("No hit landed.");
            return 0d;
        }

        static BattleSimulation Archer(bool bard)
        {
            var roster = bard ? new[] { "archer", "bard" } : new[] { "archer" };
            BattleSimulation simulation = BattleCatalog.Create(
                LoadCatalog(), "pass", One("raider"), roster, null, 1, bard ? "bard" : "archer", bard ? 1 : 0);
            Assert.IsTrue(simulation.TryPlace("archer", "p04").Accepted);
            if (bard)
                Assert.IsTrue(simulation.TryPlace("bard", "p03").Accepted);
            Assert.IsTrue(simulation.TryStartWave().Accepted);
            return simulation;
        }

        static BattleSimulation Fight(string unit, string enemy, int completedRoutes)
        {
            BattleSimulation simulation = BattleCatalog.Create(
                LoadCatalog(), "pass", One(enemy), new[] { unit }, null, 1, unit, completedRoutes);
            Assert.IsTrue(simulation.TryPlace(unit, "p04").Accepted);
            Assert.IsTrue(simulation.TryStartWave().Accepted);
            return simulation;
        }

        static BattleSimulation AuraLane(double first, double second)
        {
            var rules = new BattleRules { MaxDeployed = 4 };
            var path = new PathCourse(new[] { 0, 8 }, new[] { 0, 0 });
            var slots = new[]
            {
                new SlotSpec { Id = "a", X = 1, Y = 1 },
                new SlotSpec { Id = "b", X = 2, Y = 1 },
                new SlotSpec { Id = "c", X = 3, Y = 1 }
            };
            var units = new[]
            {
                new UnitSpec
                {
                    Id = "striker", DeployCost = 1, Damage = 10d, IntervalSeconds = 0.5d, RangeTiles = 20d,
                    DamageKind = DamageKind.Physical
                },
                new UnitSpec
                {
                    Id = "auraA", DeployCost = 1, RangeTiles = 5d, Effect = UnitEffect.DamageAura, EffectMagnitude = first
                },
                new UnitSpec
                {
                    Id = "auraB", DeployCost = 1, RangeTiles = 5d, Effect = UnitEffect.DamageAura, EffectMagnitude = second
                }
            };
            var enemies = new[]
            {
                new EnemySpec { Id = "dummy", Hp = 100d, SpeedTilesPerSecond = 0.2d, GoldReward = 1, LeakDamage = 1 }
            };
            var waves = new[]
            {
                new WaveSpec
                {
                    Number = 1,
                    HpMultiplier = 1d,
                    Groups = new[]
                    {
                        new SpawnGroupSpec { EnemyId = "dummy", Count = 1, IntervalSeconds = 1d, StartSeconds = 0d }
                    }
                }
            };
            var simulation = new BattleSimulation(
                rules, path, slots, units, enemies, waves, new[] { "striker", "auraA", "auraB" }, 20, 20, 1, "aura");
            Assert.IsTrue(simulation.TryPlace("striker", "a").Accepted);
            Assert.IsTrue(simulation.TryPlace("auraA", "b").Accepted);
            Assert.IsTrue(simulation.TryPlace("auraB", "c").Accepted);
            Assert.IsTrue(simulation.TryStartWave().Accepted);
            return simulation;
        }

        static string SecondTarget(TargetPriority priority)
        {
            BattleSimulation simulation = Lane(
                priority,
                new[] { Foe("lead", 100d, 1.5d), Foe("mid", 200d, 1d), Foe("rear", 50d, 0.5d) });
            var shots = new List<int>();
            for (int i = 0; i < 30 && shots.Count < 2; i++)
            {
                simulation.Tick();
                BattleEvent[] events = simulation.ConsumeEvents();
                for (int e = 0; e < events.Length; e++)
                {
                    if (events[e].Kind == BattleEventKind.Attacked)
                        shots.Add(events[e].OtherId);
                }
            }

            Assert.AreEqual(2, shots.Count);
            EnemyView[] alive = simulation.CopyEnemies();
            for (int i = 0; i < alive.Length; i++)
            {
                if (alive[i].EntityId == shots[1])
                    return alive[i].EnemyId;
            }

            Assert.Fail("Target left the field.");
            return null;
        }

        struct FoeSpec
        {
            public string Id;
            public double Hp;
            public double Speed;
        }

        static FoeSpec Foe(string id, double hp, double speed)
        {
            return new FoeSpec { Id = id, Hp = hp, Speed = speed };
        }

        static BattleSimulation Lane(TargetPriority priority, FoeSpec[] foes)
        {
            return Lane(priority, foes, new[]
            {
                new UnitSpec
                {
                    Id = "eye", DeployCost = 1, Damage = 5d, IntervalSeconds = 1d, RangeTiles = 30d,
                    DamageKind = DamageKind.Physical
                }
            });
        }

        static UnitSpec SlowUnit(string id, double fraction, double interval)
        {
            return new UnitSpec
            {
                Id = id,
                DeployCost = 1,
                Damage = 1d,
                IntervalSeconds = interval,
                RangeTiles = 30d,
                DamageKind = DamageKind.Magic,
                Effect = UnitEffect.Slow,
                EffectMagnitude = fraction,
                EffectSeconds = 3d
            };
        }

        static BattleSimulation Lane(TargetPriority priority, FoeSpec[] foes, UnitSpec[] units)
        {
            var rules = new BattleRules { MaxDeployed = 4 };
            var path = new PathCourse(new[] { 0, 20 }, new[] { 0, 0 });
            var slots = new[]
            {
                new SlotSpec { Id = "s", X = 1, Y = 1 },
                new SlotSpec { Id = "t", X = 2, Y = 1 }
            };
            var enemies = new EnemySpec[foes.Length];
            var groups = new SpawnGroupSpec[foes.Length];
            var roster = new string[units.Length];
            for (int i = 0; i < units.Length; i++)
                roster[i] = units[i].Id;
            for (int i = 0; i < foes.Length; i++)
            {
                enemies[i] = new EnemySpec
                {
                    Id = foes[i].Id,
                    Hp = foes[i].Hp,
                    SpeedTilesPerSecond = foes[i].Speed,
                    GoldReward = 1,
                    LeakDamage = 1
                };
                groups[i] = new SpawnGroupSpec
                {
                    EnemyId = foes[i].Id,
                    Count = 1,
                    IntervalSeconds = 1d,
                    StartSeconds = 0d
                };
            }

            var waves = new[]
            {
                new WaveSpec { Number = 1, HpMultiplier = 1d, Groups = groups }
            };
            var simulation = new BattleSimulation(rules, path, slots, units, enemies, waves, roster, 20, 20, 1, "lane");
            for (int i = 0; i < units.Length; i++)
                Assert.IsTrue(simulation.TryPlace(units[i].Id, i == 0 ? "s" : "t").Accepted, units[i].Id);

            if (units.Length == 1)
                Assert.IsTrue(simulation.TrySetPriority(simulation.CopyUnits()[0].EntityId, priority).Accepted);
            Assert.IsTrue(simulation.TryStartWave().Accepted);
            return simulation;
        }

        static List<WaveDefinition> One(string enemy)
        {
            return new List<WaveDefinition>
            {
                new WaveDefinition
                {
                    Number = 1,
                    HpMultiplier = 1d,
                    ClearGold = 0d,
                    Groups = new List<WaveGroupDefinition>
                    {
                        new WaveGroupDefinition { EnemyId = enemy, Count = 1, IntervalSeconds = 1d, StartSeconds = 0d }
                    }
                }
            };
        }

        static List<int> ShotTicks(BattleSimulation simulation, int ticks)
        {
            var shots = new List<int>();
            for (int i = 0; i < ticks && shots.Count < 2; i++)
            {
                simulation.Tick();
                BattleEvent[] events = simulation.ConsumeEvents();
                if (Count(events, BattleEventKind.Attacked) > 0)
                    shots.Add(simulation.TickCount);
            }

            return shots;
        }

        static int Count(BattleEvent[] events, BattleEventKind kind)
        {
            int count = 0;
            for (int i = 0; i < events.Length; i++)
            {
                if (events[i].Kind == kind)
                    count++;
            }

            return count;
        }

        static double DamagedAmount(BattleEvent[] events)
        {
            for (int i = 0; i < events.Length; i++)
            {
                if (events[i].Kind == BattleEventKind.Damaged)
                    return events[i].Amount;
            }

            Assert.Fail("No damage event.");
            return 0d;
        }

        static int SlowMilli(string digest)
        {
            int marker = digest.IndexOf("|e:", StringComparison.Ordinal);
            if (marker < 0)
                return 0;
            string body = digest.Substring(marker + 3);
            if (body.Length == 0)
                return 0;
            string[] fields = body.Split(',');
            if (fields.Length < 6)
                return 0;
            string milli = fields[5];
            int end = milli.IndexOf(';');
            if (end >= 0)
                milli = milli.Substring(0, end);
            return int.Parse(milli, CultureInfo.InvariantCulture);
        }

        static double DistanceOf(EnemyView[] enemies, int entityId)
        {
            for (int i = 0; i < enemies.Length; i++)
            {
                if (enemies[i].EntityId == entityId)
                    return enemies[i].Distance;
            }

            return 0d;
        }

        static void Run(BattleSimulation simulation, int ticks)
        {
            for (int i = 0; i < ticks && simulation.Phase != BattlePhase.Victory && simulation.Phase != BattlePhase.Defeat; i++)
                simulation.Tick();
        }

        static CatalogDocument LoadCatalog()
        {
            bool loaded = CatalogLoader.TryLoad(new FileContentSource(DataDirectory()), out CatalogDocument document, out string error);
            Assert.IsTrue(loaded, error);
            return document;
        }

        static RouteDefinition FindRoute(CatalogDocument document, string id)
        {
            for (int i = 0; i < document.Routes.Count; i++)
            {
                if (document.Routes[i].Id == id)
                    return document.Routes[i];
            }

            Assert.Fail("Missing route " + id);
            return null;
        }

        static EnemyDefinition FindEnemy(CatalogDocument document, string id)
        {
            for (int i = 0; i < document.Enemies.Count; i++)
            {
                if (document.Enemies[i].Id == id)
                    return document.Enemies[i];
            }

            Assert.Fail("Missing enemy " + id);
            return null;
        }

        static string DataDirectory()
        {
            return Path.Combine(UnityEngine.Application.dataPath, "Umbral/Resources/Umbral/Data");
        }

        static string ProjectRoot()
        {
            return Directory.GetParent(UnityEngine.Application.dataPath).FullName;
        }

        static string Evidence(string name)
        {
            string directory = Path.Combine(ProjectRoot(), "Docs/QA/S2");
            Directory.CreateDirectory(directory);
            return Path.Combine(directory, name);
        }

        static AssetPresence Presence()
        {
            string art = Path.Combine(ProjectRoot(), "Assets/Umbral/Art");
            var presence = new AssetPresence { RequireFiles = true };
            AddStems(presence.UnitSprites, Path.Combine(art, "Units"));
            AddStems(presence.EnemySprites, Path.Combine(art, "Enemies"));
            AddNames(presence.Portraits, Path.Combine(ProjectRoot(), "SourceArt/Portraits"));
            string audioDir = Path.Combine(ProjectRoot(), "Assets/Umbral/Audio");
            if (Directory.Exists(audioDir))
            {
                string[] files = Directory.GetFiles(audioDir, "*.wav");
                for (int i = 0; i < files.Length; i++)
                {
                    string id = Path.GetFileNameWithoutExtension(files[i]);
                    presence.AudioIds.Add(id);
                    if (!WavProbe.IsPcmMono48k16(File.ReadAllBytes(files[i]), out string wavError))
                        presence.AudioErrors[id] = wavError;
                }
            }

            return presence;
        }

        static void AddStems(HashSet<string> target, string directory)
        {
            if (!Directory.Exists(directory))
                return;
            string[] files = Directory.GetFiles(directory, "*.png");
            for (int i = 0; i < files.Length; i++)
                target.Add(Path.GetFileNameWithoutExtension(files[i]));
        }

        static void AddNames(HashSet<string> target, string directory)
        {
            if (!Directory.Exists(directory))
                return;
            string[] files = Directory.GetFiles(directory, "*.png");
            for (int i = 0; i < files.Length; i++)
                target.Add(Path.GetFileName(files[i]));
        }
    }
}
