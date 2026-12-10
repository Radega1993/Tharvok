using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Umbral.Application.Catalog;
using Umbral.Application.Content;
using Umbral.Application.Progression;
using Umbral.Application.Save;
using Umbral.Domain.Combat;
using Umbral.Domain.Progression;

namespace Umbral.Tests.EditMode
{
    public sealed class V1RemainderTests
    {
        [Test]
        public void Shield_AbsorbsTheOpeningBlow()
        {
            EnemySpec foe = Foe("bearer", 100d, Trait("initialShield", 0.25d));
            BattleSimulation simulation = Fight(10d, foe);
            simulation.Tick();
            Assert.AreEqual(100d, simulation.CopyEnemies()[0].Hp, 0.001d);
        }

        [Test]
        public void HiddenFoe_IsNotStruck_UntilTheRoadRevealsIt()
        {
            EnemySpec foe = Foe("stalker", 50d, Trait("hidden", 0.99d));
            foe.SpeedTilesPerSecond = 0.05d;
            BattleSimulation simulation = Fight(10d, foe);
            for (int i = 0; i < 8; i++)
                simulation.Tick();
            Assert.AreEqual(50d, simulation.CopyEnemies()[0].Hp, 0.001d);
        }

        [Test]
        public void Split_PaysTheParent_AndSpawnsChildrenWithoutGold()
        {
            var split = new FoeTrait { Kind = "splitOnDeath", Count = 2, Primary = 0.15d, Secondary = 1.2d, Tertiary = 1d };
            EnemySpec foe = Foe("brood", 20d, split);
            foe.GoldReward = 5;
            BattleSimulation simulation = Fight(80d, foe);
            for (int i = 0; i < 6; i++)
                simulation.Tick();
            Assert.AreEqual(1, simulation.Kills);
            Assert.AreEqual(5, simulation.Gold);
            Assert.AreEqual(2, simulation.AliveCount);
        }

        [Test]
        public void BossSummon_AddsChildren_AndDoesNotPayThem()
        {
            var summon = new FoeTrait { Kind = "summonAtHp", Count = 2, Primary = 0.1d, Secondary = 0.9d, Tertiary = 1d, Marks = new[] { 0.5d } };
            EnemySpec foe = Foe("boss", 100d, summon);
            foe.Boss = true;
            foe.GoldReward = 9;
            BattleSimulation simulation = Fight(60d, foe);
            simulation.Tick();
            Assert.AreEqual(0, simulation.Kills);
            Assert.AreEqual(0, simulation.Gold);
            Assert.AreEqual(3, simulation.AliveCount);
        }

        [Test]
        public void PhaseResist_HalvesTheHitAfterTheThreshold()
        {
            var phase = new FoeTrait { Kind = "hpPhase", Primary = 0.5d, Secondary = 0.5d, ThresholdInclusive = true };
            BattleSimulation simulation = Fight(60d, Foe("guard", 100d, phase));
            var hits = new List<double>();
            for (int i = 0; i < 20 && hits.Count < 2; i++)
            {
                simulation.Tick();
                BattleEvent[] events = simulation.ConsumeEvents();
                for (int e = 0; e < events.Length; e++)
                {
                    if (events[e].Kind == BattleEventKind.Attacked)
                        hits.Add(events[e].Amount);
                }
            }

            Assert.AreEqual(2, hits.Count);
            Assert.AreEqual(60d, hits[0], 0.001d);
            Assert.AreEqual(30d, hits[1], 0.001d);
        }

        [Test]
        public void CampaignFoes_KeepTheWrittenChieftainAura()
        {
            string path = Path.Combine(UnityEngine.Application.dataPath, "Umbral/Resources/Umbral/Data/v1_waves.json");
            Assert.IsTrue(CampaignPlan.TryLoad(File.ReadAllText(path), out string error), error);
            EnemyDefinition chieftain = null;
            List<EnemyDefinition> foes = CampaignPlan.Enemies();
            for (int i = 0; i < foes.Count; i++)
            {
                if (foes[i].Id == "chieftain")
                    chieftain = foes[i];
            }

            Assert.IsNotNull(chieftain);
            Assert.IsTrue(chieftain.Elite);
            Assert.AreEqual("resistanceAura", chieftain.Traits[0].Kind);
            Assert.AreEqual(0.08d, chieftain.Traits[0].Primary, 0.0001d);
            Assert.AreEqual(0.08d, chieftain.Traits[0].Secondary, 0.0001d);
        }

        [Test]
        public void Quality_UsesTheRaceBand_AndSkipsAFlatStat()
        {
            Assert.AreEqual("S+", TavernRules.Quality("orc", 16, 3, 5, 1));
            Assert.AreEqual("D", TavernRules.Quality("orc", 10, 2, 1, 0));
            Assert.AreEqual("D", TavernRules.Quality("goblin", 3, 1, 7, 2));
        }

        [Test]
        public void TrainMany_StopsBeforeTheClassChoice()
        {
            var profile = new ProfileState { Purse = 500 };
            profile.Heroes.Add(new RecruitedHero { Id = "h", RaceId = "human", Level = 1 });
            Assert.AreEqual(80, TavernBook.QuoteTraining(profile, "h", 5));
            Assert.AreEqual(5, TavernBook.TryTrainMany(profile, "h", 5));
            Assert.AreEqual(6, profile.Heroes[0].Level);
            Assert.AreEqual(420, profile.Purse);
            profile.Heroes[0].Level = 35;
            Assert.AreEqual(0, TavernBook.QuoteTraining(profile, "h", 10));
            Assert.AreEqual(0, TavernBook.TryTrainMany(profile, "h", 10));
            Assert.AreEqual(35, profile.Heroes[0].Level);
            Assert.AreEqual(0, TavernBook.StepsBeforeChoice(profile, "h"));
            profile.Heroes[0].Level = 40;
            profile.Heroes[0].ClassId = "mage";
            Assert.AreEqual(26, TavernBook.StepsBeforeChoice(profile, "h"));
            profile.Heroes[0].Level = 67;
            profile.Heroes[0].SpecializationId = "mage_frost";
            Assert.AreEqual(32, TavernBook.StepsBeforeChoice(profile, "h"));
        }

        [Test]
        public void Formation_RoundTrips_AndFarmStopsOnTheSecondDefeat()
        {
            var profile = new ProfileState { ProfileId = "p", Purse = 10, FarmStopDefeats = 2 };
            FormationBook.Save(profile, 1, new[] { new SavedSeat { SlotId = "s", Token = "hero:h" } });
            Assert.IsTrue(ProfileCodec.TryRead(ProfileCodec.Write(profile), out ProfileState loaded, out _, out string error), error);
            Assert.AreEqual("s", loaded.Formations[1].Seats[0].SlotId);
            Assert.AreEqual("hero:h", loaded.Formations[1].Seats[0].Token);
            Assert.IsFalse(FarmPolicy.Stop(loaded, true, 10, 0d));
            Assert.IsTrue(FarmPolicy.Stop(loaded, true, 10, 0d));
        }

        [Test]
        public void Projection_UsesTheGrowthCurve_AtTheThreeMilestones()
        {
            var profile = new ProfileState();
            var hero = new RecruitedHero { Id = "h", PhysicalBase = 5, PhysicalGrowth = 2, MagicBase = 3, MagicGrowth = 1, Level = 1 };
            Assert.AreEqual(75, TavernBook.PhysicalAt(profile, hero, 36));
            Assert.AreEqual(38, TavernBook.MagicAt(profile, hero, 36));
            Assert.AreEqual(137, TavernBook.PhysicalAt(profile, hero, 67));
            Assert.AreEqual(69, TavernBook.MagicAt(profile, hero, 67));
            Assert.AreEqual(201, TavernBook.PhysicalAt(profile, hero, 99));
            Assert.AreEqual(101, TavernBook.MagicAt(profile, hero, 99));
        }

        [Test]
        public void Shift_ShowsWhatTheNewItemChanges()
        {
            var profile = new ProfileState();
            profile.Items.Add(new OwnedItem { Id = "worn", OfferId = "blade" });
            profile.Items.Add(new OwnedItem { Id = "next", OfferId = "focus" });
            var hero = new RecruitedHero { Id = "h", WeaponId = "worn" };
            GearShift shift = TavernBook.Shift(profile, hero, "focus");
            Assert.AreEqual(-4, shift.Physical);
            Assert.AreEqual(4, shift.Magic);
        }

        [Test]
        public void RateAndHistory_UseRealGold_AndKeepTwelveRuns()
        {
            Assert.AreEqual(0, FarmPolicy.GoldPerMinute(10, 0.4d));
            Assert.AreEqual(120, FarmPolicy.GoldPerMinute(120, 60d));
            var profile = new ProfileState { ProfileId = "p" };
            for (int i = 0; i < 13; i++)
                FarmPolicy.Remember(profile, "pass", i, i * 3, "defeat");
            Assert.AreEqual(12, profile.History.Count);
            Assert.AreEqual(12, profile.History[0].Wave);
            Assert.IsTrue(ProfileCodec.TryRead(ProfileCodec.Write(profile), out ProfileState loaded, out _, out string error), error);
            Assert.AreEqual(12, loaded.History.Count);
            Assert.AreEqual("pass", loaded.History[0].RouteId);
            Assert.AreEqual(36, loaded.History[0].Gold);
        }

        [Test]
        public void Gear_StaysWithOneHero_UntilTransfer()
        {
            var profile = new ProfileState();
            profile.Heroes.Add(new RecruitedHero { Id = "a", RaceId = "human" });
            profile.Heroes.Add(new RecruitedHero { Id = "b", RaceId = "orc" });
            profile.Items.Add(new OwnedItem { Id = "blade-1", OfferId = "blade" });
            profile.Items.Add(new OwnedItem { Id = "blade-2", OfferId = "blade" });
            Assert.IsTrue(TavernBook.TryEquip(profile, "a", "blade-1"));
            Assert.IsFalse(TavernBook.TryEquip(profile, "b", "blade-1"));
            Assert.AreEqual("a", TavernBook.HolderOf(profile, "blade-1").Id);
            Assert.IsTrue(TavernBook.TryTransfer(profile, "b", "blade-1"));
            Assert.AreEqual(string.Empty, profile.Heroes[0].WeaponId);
            Assert.AreEqual("blade-1", profile.Heroes[1].WeaponId);
            Assert.IsTrue(TavernBook.TryEquip(profile, "a", "blade-2"));
            Assert.AreEqual("blade-2", profile.Heroes[0].WeaponId);
            Assert.AreEqual("blade-1", profile.Heroes[1].WeaponId);
        }

        [Test]
        public void Repair_ClearsASharedCopy_AndKeepsTheEarlierHero()
        {
            var profile = new ProfileState();
            profile.Heroes.Add(new RecruitedHero { Id = "a", WeaponId = "only" });
            profile.Heroes.Add(new RecruitedHero { Id = "b", WeaponId = "only" });
            profile.Items.Add(new OwnedItem { Id = "only", OfferId = "blade" });
            Assert.AreEqual(1, TavernBook.RepairGear(profile));
            Assert.AreEqual("only", profile.Heroes[0].WeaponId);
            Assert.AreEqual(string.Empty, profile.Heroes[1].WeaponId);
            Assert.AreEqual(0, TavernBook.RepairGear(profile));
        }

        [Test]
        public void Company_KeepsSix_AndReplacesInsteadOfDuplicating()
        {
            var profile = new ProfileState();
            for (int i = 0; i < 7; i++)
                profile.Heroes.Add(new RecruitedHero { Id = "h" + i.ToString() });
            for (int i = 0; i < 6; i++)
                Assert.IsTrue(CompanyRoster.TryAdd(profile, "h" + i.ToString()));
            Assert.IsFalse(CompanyRoster.TryAdd(profile, "h6"));
            Assert.IsTrue(CompanyRoster.TryReplace(profile, "h0", "h6"));
            Assert.IsFalse(CompanyRoster.Contains(profile, "h0"));
            Assert.IsTrue(CompanyRoster.Contains(profile, "h6"));
            Assert.AreEqual(6, CompanyRoster.Members(profile).Count);
        }

        [Test]
        public void Aptitude_IsPerfectOnlyAtTheRaceCeiling()
        {
            Assert.AreEqual(1d, TavernRules.Aptitude("orc", true, 16, 3), 0.0001d);
            Assert.AreEqual(0d, TavernRules.Aptitude("orc", true, 10, 2), 0.0001d);
            Assert.AreEqual("S+", TavernRules.Quality("orc", 16, 3, 5, 1));
        }

        [Test]
        public void MissingCompany_OnAnOldSave_PreparesTheFirstSix()
        {
            var profile = new ProfileState { ProfileId = "old" };
            for (int i = 0; i < 8; i++)
                profile.Heroes.Add(new RecruitedHero { Id = "h" + i.ToString(), RaceId = "human" });
            string json = ProfileCodec.Write(profile).Replace(",\n  \"companyIds\": [", ",\n  \"ignoredCompany\": [");
            Assert.IsTrue(ProfileCodec.TryRead(json, out ProfileState loaded, out _, out string error), error);
            Assert.AreEqual(6, loaded.CompanyIds.Count);
            Assert.AreEqual("h0", loaded.CompanyIds[0]);
            Assert.AreEqual("h5", loaded.CompanyIds[5]);
        }

        static EnemySpec Foe(string id, double hp, FoeTrait trait)
        {
            return new EnemySpec
            {
                Id = id,
                Hp = hp,
                SpeedTilesPerSecond = 0.2d,
                LeakDamage = 1,
                GoldReward = 0,
                Traits = new[] { trait }
            };
        }

        static FoeTrait Trait(string kind, double primary)
        {
            return new FoeTrait { Kind = kind, Primary = primary };
        }

        static BattleSimulation Fight(double damage, EnemySpec foe)
        {
            var rules = new BattleRules { MaxDeployed = 2, MinAttackIntervalSeconds = 0.2d, SlowCap = 0.5d };
            var path = new PathCourse(new[] { 0, 20 }, new[] { 0, 0 });
            var slot = new SlotSpec { Id = "a", X = 1, Y = 0 };
            var unit = new UnitSpec
            {
                Id = "striker",
                Damage = damage,
                IntervalSeconds = 0.35d,
                RangeTiles = 8d,
                DamageKind = DamageKind.Physical,
                TargetsAir = true
            };
            var wave = new WaveSpec
            {
                Number = 1,
                Groups = new[] { new SpawnGroupSpec { EnemyId = foe.Id, Count = 1, StartSeconds = 0d } }
            };
            var simulation = new BattleSimulation(rules, path, new[] { slot }, new[] { unit }, new[] { foe }, new[] { wave }, new[] { unit.Id }, 0, 30d, 1, "foe");
            Assert.IsTrue(simulation.TryPlaceOwned(unit.Id, "a", unit.Id).Accepted);
            Assert.IsTrue(simulation.TryStartWave().Accepted);
            return simulation;
        }
    }
}
