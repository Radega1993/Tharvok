using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Umbral.Application.Content;
using Umbral.Application.Progression;
using Umbral.Domain.Combat;
using Umbral.Domain.Content;

namespace Umbral.Tests.EditMode
{
    public sealed class KitCombatTests
    {
        [Test]
        public void Assassin_FourthHit_DealsThePreciseBlow()
        {
            List<double> hits = Hits(Kit("assassin", every: 4, direct: 1.75d), 10d, 0d, 40);
            Assert.GreaterOrEqual(hits.Count, 4);
            Assert.AreEqual(10d, hits[0], 0.001d);
            Assert.AreEqual(17.5d, hits[3], 0.001d);
        }

        [Test]
        public void Berserker_Splash_HitsAnotherEnemy_AndNotThePrimaryTwice()
        {
            BattleSimulation simulation = Lane(Kit("berserker", every: 3, splash: 0.45d, splashCount: 2, splashRadius: 1.1d), 10d, 0d, Foes(false, false));
            int splashes = 0;
            for (int tick = 0; tick < 24; tick++)
            {
                simulation.Tick();
                BattleEvent[] events = simulation.ConsumeEvents();
                for (int i = 0; i < events.Length; i++)
                {
                    if (events[i].Kind == BattleEventKind.Damaged && events[i].Token == "splash")
                    {
                        splashes++;
                        Assert.AreEqual(4.5d, events[i].Amount, 0.001d);
                    }
                }
            }

            Assert.GreaterOrEqual(splashes, 1);
        }

        [Test]
        public void Warlock_Vulnerability_RaisesTheNextHit()
        {
            List<double> hits = Hits(Kit("warlock", every: 3, vulnerable: 0.12d, vulnerableSeconds: 3d), 100d, 0d, 30);
            Assert.GreaterOrEqual(hits.Count, 4);
            Assert.AreEqual(100d, hits[2], 0.001d);
            Assert.AreEqual(112d, hits[3], 0.001d);
        }

        [Test]
        public void Cleric_DoesNotStrike_AndRaisesAnAlly()
        {
            var rules = new BattleRules { MaxDeployed = 4, MinAttackIntervalSeconds = 0.2d };
            var path = new PathCourse(new[] { 0, 12 }, new[] { 0, 0 });
            var slots = new[]
            {
                new SlotSpec { Id = "a", X = 1, Y = 0 },
                new SlotSpec { Id = "b", X = 2, Y = 0 }
            };
            var striker = new UnitSpec
            {
                Id = "striker",
                Damage = 10d,
                IntervalSeconds = 0.35d,
                RangeTiles = 8d,
                DamageKind = DamageKind.Physical,
                PreparedStrike = true,
                TargetsAir = true
            };
            UnitSpec cleric = Kit("cleric", attacks: false, aura: 0.12d);
            cleric.Effect = UnitEffect.DamageAura;
            cleric.EffectMagnitude = 0.12d;
            cleric.RangeTiles = 6d;
            var enemies = new[] { new EnemySpec { Id = "dummy", Hp = 500d, SpeedTilesPerSecond = 0.2d, GoldReward = 1, LeakDamage = 1 } };
            var waves = new[]
            {
                new WaveSpec
                {
                    Number = 1,
                    Groups = new[] { new SpawnGroupSpec { EnemyId = "dummy", Count = 1, StartSeconds = 0d } }
                }
            };
            var simulation = new BattleSimulation(rules, path, slots, new[] { striker, cleric }, enemies, waves, new[] { "striker", "cleric" }, 20, 20, 1, "cleric");
            Assert.IsTrue(simulation.TryPlaceHero(striker, "a", "striker").Accepted);
            Assert.IsTrue(simulation.TryPlaceHero(cleric, "b", "cleric").Accepted);
            Assert.IsTrue(simulation.TryStartWave().Accepted);
            var amounts = new List<double>();
            for (int i = 0; i < 12; i++)
            {
                simulation.Tick();
                BattleEvent[] events = simulation.ConsumeEvents();
                for (int e = 0; e < events.Length; e++)
                {
                    if (events[e].Kind != BattleEventKind.Attacked)
                        continue;
                    Assert.AreNotEqual("cleric", events[e].Token);
                    amounts.Add(events[e].Amount);
                }
            }

            Assert.GreaterOrEqual(amounts.Count, 1);
            Assert.AreEqual(11.2d, amounts[0], 0.001d);
        }

        [Test]
        public void Executioner_KillsAWeakFoe_AndCannotFinishABoss()
        {
            UnitSpec kit = Kit("assassin_executioner", every: 1, direct: 1d, executeBelow: 1.01d);
            Assert.AreEqual(0d, Remaining(kit, boss: false));
            Assert.AreEqual(99d, Remaining(kit, boss: true), 0.001d);
        }

        [Test]
        public void Necromancer_PoisonTicks_WithoutAnotherSpecial()
        {
            UnitSpec kit = Kit("necromancer", every: 3, dot: 0.5d, dotSeconds: 3d);
            BattleSimulation simulation = Lane(kit, 10d, 0d, Foes(false));
            int dots = 0;
            int abilities = 0;
            for (int i = 0; i < 30; i++)
            {
                simulation.Tick();
                BattleEvent[] events = simulation.ConsumeEvents();
                for (int e = 0; e < events.Length; e++)
                {
                    if (events[e].Kind == BattleEventKind.Ability)
                        abilities++;
                    if (events[e].Token == "dot")
                    {
                        dots++;
                        Assert.AreEqual(2.5d, events[e].Amount, 0.001d);
                    }
                }
            }

            Assert.AreEqual(1, abilities);
            Assert.GreaterOrEqual(dots, 1);
        }

        [Test]
        public void Sentinel_AimsAtTheFlyerFirst()
        {
            UnitSpec kit = Kit("sentinel", prefersAir: true, airBonus: 0.25d);
            BattleSimulation simulation = Lane(kit, 10d, 0d, Foes(false, true));
            int airHits = 0;
            int groundHits = 0;
            for (int tick = 0; tick < 8; tick++)
            {
                simulation.Tick();
                BattleEvent[] events = simulation.ConsumeEvents();
                for (int i = 0; i < events.Length; i++)
                {
                    if (events[i].Kind != BattleEventKind.Damaged || events[i].Token == "splash")
                        continue;
                    if (events[i].Token == "flyer")
                        airHits++;
                    if (events[i].Token == "walker")
                        groundHits++;
                }
            }

            Assert.Greater(airHits, 0);
            Assert.AreEqual(0, groundHits);
        }

        [Test]
        public void EveryCatalogKit_MatchesItsWrittenBlow()
        {
            string root = Path.Combine("Assets", "Umbral", "Resources", "Umbral", "Data");
            Assert.IsTrue(V1Content.TryParse(
                File.ReadAllText(Path.Combine(root, "v1_races.json")),
                File.ReadAllText(Path.Combine(root, "v1_classes.json")),
                File.ReadAllText(Path.Combine(root, "v1_items.json")),
                File.ReadAllText(Path.Combine(root, "v1_economy.json")),
                out string error), error);
            int checkedKits = 0;
            for (int rank = 1; rank <= 2; rank++)
            {
                var cards = new List<ClassCard>();
                V1Content.CopyRank(rank, cards);
                for (int i = 0; i < cards.Count; i++)
                {
                    ClassCard card = cards[i];
                    var hero = new RecruitedHero
                    {
                        Id = "h0",
                        RaceId = "human",
                        Level = 1,
                        PhysicalBase = 20,
                        PhysicalGrowth = 1,
                        MagicBase = 20,
                        MagicGrowth = 1,
                        CooldownSeconds = 1d,
                        RangeTiles = 6d,
                        ClassId = card.Numbers.Rank == 1 ? card.Id : card.Numbers.ParentId,
                        SpecializationId = card.Numbers.Rank == 2 ? card.Id : string.Empty
                    };
                    UnitSpec spec = TavernBook.BattleSpec(new ProfileState(), hero);
                    Assert.IsTrue(spec.HasKit, card.Id);
                    if (!card.Numbers.Attacks)
                    {
                        Assert.AreEqual(UnitEffect.DamageAura, spec.Effect, card.Id);
                        Assert.AreEqual(card.Numbers.AuraDamage, spec.EffectMagnitude, 0.001d, card.Id);
                        checkedKits++;
                        continue;
                    }

                    spec.IntervalSeconds = 0.35d;
                    spec.BaseInterval = 0.35d;
                    spec.CooldownCut = 0d;
                    List<double> hits = Hits(spec, spec.Damage, spec.MagicDamage, 40);
                    Assert.GreaterOrEqual(hits.Count, 1, card.Id);
                    double scale = card.Numbers.Ability.Direct > 0d ? card.Numbers.Ability.Direct : 1d;
                    if (card.Numbers.Ability.Crit > 1d)
                        scale *= card.Numbers.Ability.Crit;
                    if (card.Numbers.Ability.Every > 0)
                    {
                        Assert.GreaterOrEqual(hits.Count, card.Numbers.Ability.Every, card.Id);
                        double expected = hits[0] * scale;
                        if (card.Numbers.Ability.MagicFromStat > 0d)
                            expected += 20d * card.Numbers.Ability.MagicFromStat;
                        Assert.AreEqual(expected, hits[card.Numbers.Ability.Every - 1], 0.05d, card.Id);
                    }

                    checkedKits++;
                }
            }

            Assert.AreEqual(36, checkedKits);
        }

        static double Remaining(UnitSpec kit, bool boss)
        {
            EnemySpec[] foes = Foes(false);
            foes[0].Hp = 100d;
            foes[0].Boss = boss;
            BattleSimulation simulation = Lane(kit, 1d, 0d, foes);
            Pump(simulation, 4);
            EnemyView[] alive = simulation.CopyEnemies();
            return alive.Length == 0 ? 0d : alive[0].Hp;
        }

        static List<double> Hits(UnitSpec kit, double physical, double magic, int ticks)
        {
            kit.Damage = physical;
            kit.MagicDamage = magic;
            BattleSimulation simulation = Lane(kit, physical, magic, Foes(false));
            var hits = new List<double>();
            for (int i = 0; i < ticks; i++)
            {
                simulation.Tick();
                BattleEvent[] events = simulation.ConsumeEvents();
                for (int e = 0; e < events.Length; e++)
                {
                    if (events[e].Kind == BattleEventKind.Attacked)
                        hits.Add(events[e].Amount);
                }
            }

            return hits;
        }

        static BattleSimulation Lane(UnitSpec kit, double physical, double magic, EnemySpec[] foes)
        {
            kit.Damage = physical;
            kit.MagicDamage = magic;
            if (kit.RangeTiles <= 0d)
                kit.RangeTiles = 8d;
            if (kit.IntervalSeconds <= 0d)
                kit.IntervalSeconds = 0.35d;
            var rules = new BattleRules { MaxDeployed = 4, MinAttackIntervalSeconds = 0.2d, SlowCap = 0.5d, AuraCap = 0.25d };
            var path = new PathCourse(new[] { 0, 20 }, new[] { 0, 0 });
            var slots = new[] { new SlotSpec { Id = "a", X = 1, Y = 0 } };
            var waves = new WaveSpec[1];
            var groups = new SpawnGroupSpec[foes.Length];
            for (int i = 0; i < foes.Length; i++)
                groups[i] = new SpawnGroupSpec { EnemyId = foes[i].Id, Count = 1, StartSeconds = 0d };
            waves[0] = new WaveSpec { Number = 1, Groups = groups };
            var simulation = new BattleSimulation(
                rules, path, slots, new[] { kit }, foes, waves, new[] { kit.Id }, 20, 20, 1, "kit");
            Assert.IsTrue(simulation.TryPlaceHero(kit, "a", kit.Id).Accepted);
            Assert.IsTrue(simulation.TryStartWave().Accepted);
            return simulation;
        }

        static UnitSpec Kit(
            string id,
            int every = 0,
            double direct = 1d,
            double splash = 0d,
            int splashCount = 0,
            double splashRadius = 0d,
            double vulnerable = 0d,
            double vulnerableSeconds = 0d,
            double dot = 0d,
            double dotSeconds = 0d,
            double executeBelow = 0d,
            bool attacks = true,
            double aura = 0d,
            bool prefersAir = false,
            double airBonus = 0d)
        {
            return new UnitSpec
            {
                Id = id,
                HasKit = true,
                PrefersAir = prefersAir,
                PreparedStrike = true,
                TargetsAir = true,
                DamageKind = attacks ? DamageKind.Physical : DamageKind.None,
                RangeTiles = 8d,
                IntervalSeconds = 0.35d,
                BaseInterval = 0.35d,
                Kit = new ClassNumbers
                {
                    Id = id,
                    Attacks = attacks,
                    AirDamageBonus = airBonus,
                    PrioritizeAir = prefersAir,
                    AuraDamage = aura,
                    Ability = new AbilityNumbers
                    {
                        Every = every,
                        Direct = direct,
                        Splash = splash,
                        SplashCount = splashCount,
                        SplashRadius = splashRadius,
                        Vulnerable = vulnerable,
                        VulnerableSeconds = vulnerableSeconds,
                        Dot = dot,
                        DotSeconds = dotSeconds,
                        ExecuteBelow = executeBelow
                    }
                }
            };
        }

        static EnemySpec[] Foes(params bool[] air)
        {
            var foes = new EnemySpec[air.Length];
            for (int i = 0; i < air.Length; i++)
            {
                foes[i] = new EnemySpec
                {
                    Id = air[i] ? "flyer" : i == 0 ? "walker" : "walker" + i,
                    Hp = 500d,
                    SpeedTilesPerSecond = 0.05d,
                    Air = air[i],
                    GoldReward = 1,
                    LeakDamage = 1
                };
            }

            return foes;
        }

        static void Pump(BattleSimulation simulation, int ticks)
        {
            for (int i = 0; i < ticks; i++)
                simulation.Tick();
        }

        static BattleEvent[] Drain(BattleSimulation simulation)
        {
            return simulation.ConsumeEvents();
        }
    }
}
