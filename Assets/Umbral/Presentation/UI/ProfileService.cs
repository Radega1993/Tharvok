using System;
using System.Collections.Generic;
using System.Globalization;
using Umbral.Application.Catalog;
using Umbral.Application.Progression;
using Umbral.Application.Save;
using Umbral.Domain.Progression;
using UnityEngine;

namespace Umbral.Presentation.UI
{
    /// <summary>
    /// One local profile for the process. The directory can be redirected in tests.
    /// </summary>
    public static class ProfileService
    {
        static string _directory;
        static ProfileStore _store;
        static bool _booted;

        public static ProfileState Profile { get; private set; }
        public static ProfileLoadKind Kind { get; private set; } = ProfileLoadKind.Missing;

        public static bool Interrupted => Profile != null && !string.IsNullOrEmpty(Profile.OpenRunId);

        public static void UseDirectory(string directory)
        {
            _directory = directory;
            _store = null;
            _booted = false;
            Profile = null;
            Kind = ProfileLoadKind.Missing;
        }

        public static void Boot(CatalogDocument catalog)
        {
            if (_booted && _store != null)
                return;
            string directory = string.IsNullOrEmpty(_directory)
                ? System.IO.Path.Combine(UnityEngine.Application.persistentDataPath, "Umbral")
                : _directory;
            _store = new ProfileStore(directory);
            ProfileLoad load = _store.Load();
            Kind = load.Kind;
            Profile = load.Profile;
            if (Profile != null && catalog != null)
                CampaignBook.SanitizeRoster(Profile, catalog, 6);
            if (Profile != null && !Profile.TavernReady && _store != null && !_store.WritesBlocked)
            {
                Profile.Purse += TavernRules.StartingPurse;
                Profile.TavernReady = true;
                Save();
            }

            _booted = true;
            ApplySettings();
        }

        public static bool EnsureCreated(CatalogDocument catalog)
        {
            Boot(catalog);
            if (Kind == ProfileLoadKind.Corrupt || Kind == ProfileLoadKind.NewerSchema)
                return false;
            if (Profile != null)
                return true;
            Profile = Create(catalog);
            Kind = ProfileLoadKind.Loaded;
            return Save();
        }

        public static bool ConfirmNew(CatalogDocument catalog)
        {
            Boot(catalog);
            if (_store == null || _store.WritesBlocked)
                return false;
            Profile = Create(catalog);
            Kind = ProfileLoadKind.Loaded;
            return Save();
        }

        public static bool Save()
        {
            if (_store == null || Profile == null)
                return false;
            Profile.LastPlayedUtc = Now();
            bool saved = _store.Save(Profile);
            ApplySettings();
            return saved;
        }

        public static void BeginRun(string runId, int seed)
        {
            if (Profile == null)
                return;
            Profile.OpenRunId = runId ?? string.Empty;
            Profile.NextSeed = seed + 1;
            Save();
        }

        public static void AcknowledgeInterrupt()
        {
            if (Profile == null)
                return;
            Profile.OpenRunId = string.Empty;
            Save();
        }

        public static SettlementReport Settle(RunOutcome outcome, CatalogDocument catalog)
        {
            var report = new SettlementReport();
            if (Profile == null)
                return report;
            report = CampaignBook.Settle(Profile, outcome, catalog, Now());
            if (report.Applied)
                Save();
            return report;
        }

        public static void ApplySettings()
        {
            if (Profile == null || Profile.Settings == null)
                return;
            Loc.SetLocale(Profile.Settings.Locale);
            UiMetrics.Apply(Profile.Settings);
        }

        /// <summary>
        /// Reads saved volume and locale for the intro. Does not create, grant, or write the profile.
        /// </summary>
        public static void ApplySavedAudio()
        {
            if (_booted)
            {
                ApplySettings();
                return;
            }

            string directory = string.IsNullOrEmpty(_directory)
                ? System.IO.Path.Combine(UnityEngine.Application.persistentDataPath, "Umbral")
                : _directory;
            ProfileLoad load = new ProfileStore(directory).Load();
            if (load.Profile == null || load.Profile.Settings == null)
                return;
            Loc.SetLocale(load.Profile.Settings.Locale);
            UiMetrics.Apply(load.Profile.Settings);
        }

        static ProfileState Create(CatalogDocument catalog)
        {
            var starters = new List<string>();
            if (catalog != null)
            {
                for (int i = 0; i < catalog.Units.Count && starters.Count < 6; i++)
                {
                    if (catalog.Units[i].UnlockAfterRoute == 0)
                        starters.Add(catalog.Units[i].Id);
                }
            }

            string now = Now();
            Guid id = Guid.NewGuid();
            byte[] raw = id.ToByteArray();
            int tavernSeed = raw[0] | (raw[1] << 8) | (raw[2] << 16) | (raw[3] << 24);
            tavernSeed &= 0x7fffffff;
            if (tavernSeed < 1)
                tavernSeed = 1;
            return new ProfileState
            {
                ProfileId = id.ToString("N"),
                CreatedUtc = now,
                LastPlayedUtc = now,
                Roster = starters,
                NextSeed = 1,
                Purse = TavernRules.StartingPurse,
                TavernSeed = tavernSeed,
                TavernReady = true,
                ContentVersion = Umbral.Domain.Content.V11Rules.ContentVersion,
                PrepSeconds = 5
            };
        }

        static string Now()
        {
            return DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
        }
    }

    public static class GameLaunch
    {
        public static string RouteId = "pass";
        public static string RunId = string.Empty;
        public static int Seed = 1;
        public static int StartWave = 1;
        public static LaunchPlace[] Places;

        public struct LaunchPlace
        {
            public string Token;
            public string UnitId;
            public string SlotId;
        }

        public static void Prepare(ProfileState profile, string routeId)
        {
            RouteId = routeId;
            RunId = Guid.NewGuid().ToString("N");
            Seed = profile == null || profile.NextSeed < 1 ? 1 : profile.NextSeed;
        }
    }
}
