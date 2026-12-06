using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Umbral.Application.Catalog;
using Umbral.Application.Progression;
using Umbral.Application.Save;

namespace Umbral.Tests.EditMode
{
    public sealed class Sprint3SaveTests
    {
        [Test]
        public void Rank_CarriesRemainder_AndCapDropsExtra()
        {
            var unit = new UnitProgress { Id = "defender", Rank = 1, Xp = 0 };
            CampaignBook.AddExperience(unit, 80, 10, 70, 25);
            Assert.AreEqual(2, unit.Rank);
            Assert.AreEqual(10, unit.Xp);

            var climber = new UnitProgress { Id = "archer", Rank = 1, Xp = 0 };
            CampaignBook.AddExperience(climber, 70 + 95, 10, 70, 25);
            Assert.AreEqual(3, climber.Rank);
            Assert.AreEqual(0, climber.Xp);

            var capped = new UnitProgress { Id = "runemage", Rank = 10, Xp = 40 };
            CampaignBook.AddExperience(capped, 500, 10, 70, 25);
            Assert.AreEqual(10, capped.Rank);
            Assert.AreEqual(0, capped.Xp);
        }

        [Test]
        public void Medals_UseFinalGate_AndNeverOnDefeat()
        {
            Assert.AreEqual(3, CampaignBook.MedalFor(RunFinish.Victory, 15d));
            Assert.AreEqual(3, CampaignBook.MedalFor(RunFinish.Victory, 20d));
            Assert.AreEqual(2, CampaignBook.MedalFor(RunFinish.Victory, 8d));
            Assert.AreEqual(1, CampaignBook.MedalFor(RunFinish.Victory, 4d));
            Assert.AreEqual(0, CampaignBook.MedalFor(RunFinish.Defeat, 0d));
            Assert.AreEqual(0, CampaignBook.MedalFor(RunFinish.Abandon, 19d));
        }

        [Test]
        public void Defeat_GivesXpForFinishedWaves_AndDoesNotUnlock()
        {
            CatalogDocument catalog = Sample();
            ProfileState profile = NewProfile();
            SettlementReport report = CampaignBook.Settle(profile, Outcome("run-loss", RunFinish.Defeat, 2, 0d), catalog, "t1");
            Assert.IsTrue(report.Applied);
            Assert.AreEqual(20, report.XpEach);
            Assert.AreEqual(0, report.Medal);
            Assert.AreEqual(0, profile.CompletedRoutes);
            Assert.AreEqual(0, report.UnlockedUnits.Count);
            Assert.AreEqual(20, CampaignBook.RankOf(profile, "defender") == 1 ? XpOf(profile, "defender") : -1);
        }

        [Test]
        public void Victory_UnlocksTheNextRoute_RepeatDoesNot()
        {
            CatalogDocument catalog = Sample();
            ProfileState profile = NewProfile();
            SettlementReport first = CampaignBook.Settle(profile, Outcome("run-win", RunFinish.Victory, 15, 16d), catalog, "t2");
            Assert.IsTrue(first.Applied);
            Assert.AreEqual(3, first.Medal);
            Assert.AreEqual(1, profile.CompletedRoutes);
            CollectionAssert.Contains(first.UnlockedRoutes, "forest");
            CollectionAssert.Contains(first.UnlockedUnits, "groshak");
            Assert.IsFalse(first.UnlockedUnits.Contains("orc"));

            SettlementReport again = CampaignBook.Settle(profile, Outcome("run-win-2", RunFinish.Victory, 15, 4d), catalog, "t3");
            Assert.AreEqual(1, again.CompletedRoutes);
            Assert.AreEqual(3, CampaignBook.MedalOf(profile, "pass"));
            Assert.AreEqual(0, again.UnlockedRoutes.Count);

            SettlementReport forest = CampaignBook.Settle(profile, Outcome("run-forest", RunFinish.Victory, 15, 9d, "forest", 1), catalog, "t4");
            Assert.AreEqual(2, forest.CompletedRoutes);
            CollectionAssert.Contains(forest.UnlockedUnits, "orc");
            CollectionAssert.Contains(forest.UnlockedRoutes, "ridge");
        }

        [Test]
        public void Abandon_CountsOnlyClosedWaves()
        {
            CatalogDocument catalog = Sample();
            ProfileState profile = NewProfile();
            SettlementReport report = CampaignBook.Settle(profile, Outcome("run-leave", RunFinish.Abandon, 0, 20d), catalog, "t5");
            Assert.IsTrue(report.Applied);
            Assert.AreEqual(0, report.XpEach);
            Assert.AreEqual(0, profile.CompletedRoutes);
            Assert.AreEqual(0, XpOf(profile, "archer"));
        }

        [Test]
        public void SameRun_IsIgnoredTheSecondTime()
        {
            CatalogDocument catalog = Sample();
            ProfileState profile = NewProfile();
            RunOutcome outcome = Outcome("same-run", RunFinish.Victory, 15, 10d);
            Assert.IsTrue(CampaignBook.Settle(profile, outcome, catalog, "t6").Applied);
            int xp = XpOf(profile, "defender");
            SettlementReport second = CampaignBook.Settle(profile, outcome, catalog, "t7");
            Assert.IsTrue(second.Duplicate);
            Assert.IsFalse(second.Applied);
            Assert.AreEqual(xp, XpOf(profile, "defender"));
            Assert.AreEqual(1, profile.ProcessedRunIds.Count);
        }

        [Test]
        public void Save_Roundtrip_CloseAndReopen()
        {
            string directory = FreshDirectory();
            try
            {
                var store = new ProfileStore(directory);
                ProfileState profile = NewProfile();
                profile.ProfileId = "profile-close";
                profile.Settings.Locale = "en";
                profile.Settings.Master = 0.4d;
                Assert.IsTrue(store.Save(profile));
                var reopened = new ProfileStore(directory);
                ProfileLoad load = reopened.Load();
                Assert.AreEqual(ProfileLoadKind.Loaded, load.Kind);
                Assert.AreEqual("profile-close", load.Profile.ProfileId);
                Assert.AreEqual("en", load.Profile.Settings.Locale);
                Assert.AreEqual(0.4d, load.Profile.Settings.Master, 0.001d);
                Assert.AreEqual(3, load.Profile.Roster.Count);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public void InterruptedRun_SurvivesRestart_WithoutXp()
        {
            string directory = FreshDirectory();
            try
            {
                var store = new ProfileStore(directory);
                ProfileState profile = NewProfile();
                profile.OpenRunId = "left-open";
                Assert.IsTrue(store.Save(profile));
                ProfileLoad load = new ProfileStore(directory).Load();
                Assert.AreEqual("left-open", load.Profile.OpenRunId);
                Assert.AreEqual(0, load.Profile.Units.Count);
                load.Profile.OpenRunId = string.Empty;
                Assert.IsTrue(new ProfileStore(directory).Save(load.Profile));
                ProfileLoad cleared = new ProfileStore(directory).Load();
                Assert.AreEqual(string.Empty, cleared.Profile.OpenRunId);
                Assert.AreEqual(0, cleared.Profile.Units.Count);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public void TruncatedPrimary_RestoresBackup_AndDoesNotInventAProfile()
        {
            string directory = FreshDirectory();
            try
            {
                var store = new ProfileStore(directory);
                ProfileState first = NewProfile();
                first.ProfileId = "backup-id";
                Assert.IsTrue(store.Save(first));
                ProfileState second = NewProfile();
                second.ProfileId = "primary-id";
                second.Roster = first.Roster;
                Assert.IsTrue(store.Save(second));
                File.WriteAllText(store.PrimaryPath, "{");
                ProfileLoad load = new ProfileStore(directory).Load();
                Assert.AreEqual(ProfileLoadKind.RecoveredFromBackup, load.Kind);
                Assert.AreEqual("backup-id", load.Profile.ProfileId);
                Assert.IsTrue(File.ReadAllText(store.PrimaryPath).Contains("backup-id"));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public void BothCopiesCorrupt_StayOnDisk_UntilAConfirmedReplacement()
        {
            string directory = FreshDirectory();
            try
            {
                var store = new ProfileStore(directory);
                File.WriteAllText(store.PrimaryPath, "{");
                File.WriteAllText(store.BackupPath, "{");
                ProfileLoad load = store.Load();
                Assert.AreEqual(ProfileLoadKind.Corrupt, load.Kind);
                Assert.IsNull(load.Profile);
                Assert.AreEqual("{", File.ReadAllText(store.PrimaryPath));
                Assert.IsFalse(store.Save(null));
                Assert.AreEqual("{", File.ReadAllText(store.PrimaryPath));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public void NewerSchema_IsNotOverwritten()
        {
            string directory = FreshDirectory();
            try
            {
                var store = new ProfileStore(directory);
                const string newer = "{\"schemaVersion\":2,\"profileId\":\"future\"}";
                File.WriteAllText(store.PrimaryPath, newer);
                ProfileLoad load = store.Load();
                Assert.AreEqual(ProfileLoadKind.NewerSchema, load.Kind);
                Assert.IsFalse(store.Save(NewProfile()));
                Assert.AreEqual(newer, File.ReadAllText(store.PrimaryPath));
                ProfileLoad again = new ProfileStore(directory).Load();
                Assert.AreEqual(ProfileLoadKind.NewerSchema, again.Kind);
                Assert.IsFalse(new ProfileStore(directory).Save(NewProfile()));
                Assert.AreEqual(newer, File.ReadAllText(store.PrimaryPath));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public void Roster_DropsLockedIds_AndKeepsAtLeastOneStarter()
        {
            CatalogDocument catalog = Sample();
            ProfileState profile = NewProfile();
            profile.Roster.Clear();
            profile.Roster.Add("orc");
            profile.Roster.Add("missing");
            CampaignBook.SanitizeRoster(profile, catalog, 6);
            CollectionAssert.DoesNotContain(profile.Roster, "orc");
            CollectionAssert.Contains(profile.Roster, "defender");
            Assert.IsFalse(CampaignBook.TryToggleRoster(profile, catalog, "orc", 6));
            Assert.IsTrue(CampaignBook.TryToggleRoster(profile, catalog, "archer", 6));
        }

        static int XpOf(ProfileState profile, string id)
        {
            for (int i = 0; i < profile.Units.Count; i++)
            {
                if (profile.Units[i].Id == id)
                    return profile.Units[i].Xp;
            }

            return 0;
        }

        static ProfileState NewProfile()
        {
            return new ProfileState
            {
                ProfileId = "p",
                CreatedUtc = "t0",
                LastPlayedUtc = "t0",
                Roster = new List<string> { "defender", "archer", "runemage" }
            };
        }

        static RunOutcome Outcome(string runId, RunFinish finish, int waves, double gate)
        {
            return Outcome(runId, finish, waves, gate, "pass", 0);
        }

        static RunOutcome Outcome(string runId, RunFinish finish, int waves, double gate, string routeId, int routeIndex)
        {
            return new RunOutcome
            {
                RunId = runId,
                RouteId = routeId,
                RouteIndex = routeIndex,
                Finish = finish,
                CompletedWaves = waves,
                WaveReached = waves,
                GateHp = gate
            };
        }

        static CatalogDocument Sample()
        {
            return new CatalogDocument
            {
                Balance = new BalanceDefinition
                {
                    XpPerWave = 10,
                    XpRankBase = 70,
                    XpRankIncrement = 25,
                    MaxPersistentRank = 10
                },
                Units = new List<UnitDefinition>
                {
                    new UnitDefinition { Id = "defender", UnlockAfterRoute = 0, Name = "Defensor" },
                    new UnitDefinition { Id = "archer", UnlockAfterRoute = 0, Name = "Arquera" },
                    new UnitDefinition { Id = "runemage", UnlockAfterRoute = 0, Name = "Maestra" },
                    new UnitDefinition { Id = "groshak", UnlockAfterRoute = 1, Name = "Groshak" },
                    new UnitDefinition { Id = "orc", UnlockAfterRoute = 2, Name = "Orco" }
                },
                Routes = new List<RouteDefinition>
                {
                    new RouteDefinition { Id = "pass", RouteIndex = 0, Name = "Paso" },
                    new RouteDefinition { Id = "forest", RouteIndex = 1, Name = "Bosque" },
                    new RouteDefinition { Id = "ridge", RouteIndex = 2, Name = "Cornisa" }
                }
            };
        }

        static string FreshDirectory()
        {
            string directory = Path.Combine(Path.GetTempPath(), "umbral-s3-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            return directory;
        }
    }
}
