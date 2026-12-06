using System;
using System.Collections.Generic;
using Umbral.Application.Catalog;

namespace Umbral.Application.Progression
{
    public enum RunFinish
    {
        Victory,
        Defeat,
        Abandon
    }

    public sealed class RunOutcome
    {
        public string RunId;
        public string RouteId;
        public int RouteIndex;
        public RunFinish Finish;
        public int CompletedWaves;
        public int WaveReached;
        public int Kills;
        public int Leaks;
        public double GateHp;
    }

    public sealed class SettlementReport
    {
        public bool Applied;
        public bool Duplicate;
        public int XpEach;
        public int Medal;
        public int CompletedRoutes;
        public readonly List<string> RankChanges = new List<string>();
        public readonly List<string> UnlockedUnits = new List<string>();
        public readonly List<string> UnlockedRoutes = new List<string>();
    }

    /// <summary>
    /// Rank, medals and route unlocks. Repeating a finished route does not advance the campaign counter.
    /// </summary>
    public static class CampaignBook
    {
        public static int RankThreshold(int rank, int baseXp, int increment)
        {
            if (rank < 1)
                rank = 1;
            return baseXp + increment * (rank - 1);
        }

        public static void AddExperience(UnitProgress unit, int gain, int maxRank, int baseXp, int increment)
        {
            if (unit.Rank < 1)
                unit.Rank = 1;
            if (unit.Rank >= maxRank)
            {
                unit.Xp = 0;
                return;
            }

            if (gain > 0)
                unit.Xp += gain;
            while (unit.Rank < maxRank && unit.Xp >= RankThreshold(unit.Rank, baseXp, increment))
            {
                unit.Xp -= RankThreshold(unit.Rank, baseXp, increment);
                unit.Rank++;
            }

            if (unit.Rank >= maxRank)
                unit.Xp = 0;
        }

        public static int MedalFor(RunFinish finish, double gateHp)
        {
            if (finish != RunFinish.Victory)
                return 0;
            if (gateHp >= 15d)
                return 3;
            if (gateHp >= 8d)
                return 2;
            if (gateHp > 0d)
                return 1;
            return 0;
        }

        public static int CompletedWaveCount(bool victory, bool runningOrDefeat, int currentWaveNumber, int waveCount)
        {
            if (victory)
                return waveCount;
            if (runningOrDefeat)
                return currentWaveNumber > 0 ? currentWaveNumber - 1 : 0;
            return currentWaveNumber < 0 ? 0 : currentWaveNumber;
        }

        public static bool RouteUnlocked(int routeIndex, int completedRoutes)
        {
            return routeIndex <= completedRoutes;
        }

        public static bool UnitUnlocked(int unlockAfterRoute, int completedRoutes)
        {
            return unlockAfterRoute <= completedRoutes;
        }

        public static SettlementReport Settle(ProfileState profile, RunOutcome outcome, CatalogDocument catalog, string utc)
        {
            var report = new SettlementReport();
            if (profile == null || outcome == null || string.IsNullOrEmpty(outcome.RunId))
                return report;
            if (profile.ProcessedRunIds.Contains(outcome.RunId))
            {
                report.Duplicate = true;
                report.CompletedRoutes = profile.CompletedRoutes;
                return report;
            }

            int xpPerWave = catalog != null && catalog.Balance != null ? catalog.Balance.XpPerWave : 10;
            int maxRank = catalog != null && catalog.Balance != null && catalog.Balance.MaxPersistentRank > 0
                ? catalog.Balance.MaxPersistentRank
                : 10;
            int baseXp = catalog != null && catalog.Balance != null ? catalog.Balance.XpRankBase : 70;
            int increment = catalog != null && catalog.Balance != null ? catalog.Balance.XpRankIncrement : 25;
            int waves = outcome.CompletedWaves < 0 ? 0 : outcome.CompletedWaves;
            int gain = xpPerWave * waves;
            report.XpEach = gain;

            for (int i = 0; i < profile.Roster.Count; i++)
            {
                UnitProgress progress = FindOrAdd(profile, profile.Roster[i]);
                int before = progress.Rank;
                AddExperience(progress, gain, maxRank, baseXp, increment);
                if (progress.Rank != before)
                    report.RankChanges.Add(progress.Id + ":" + before.ToString() + "->" + progress.Rank.ToString());
            }

            int medal = MedalFor(outcome.Finish, outcome.GateHp);
            report.Medal = medal;
            if (medal > 0)
            {
                int previous = MedalOf(profile, outcome.RouteId);
                if (medal > previous)
                    SetMedal(profile, outcome.RouteId, medal);
                else
                    report.Medal = previous;
            }

            int beforeRoutes = profile.CompletedRoutes;
            if (outcome.Finish == RunFinish.Victory && outcome.RouteIndex == profile.CompletedRoutes)
                profile.CompletedRoutes++;
            if (outcome.Finish == RunFinish.Victory)
                TavernBook.OnVictory(profile);
            if (outcome.Finish == RunFinish.Victory && !profile.CompletedRouteIds.Contains(outcome.RouteId))
                profile.CompletedRouteIds.Add(outcome.RouteId);

            if (catalog != null)
            {
                for (int i = 0; i < catalog.Units.Count; i++)
                {
                    UnitDefinition unit = catalog.Units[i];
                    if (unit.UnlockAfterRoute > beforeRoutes && unit.UnlockAfterRoute <= profile.CompletedRoutes)
                        report.UnlockedUnits.Add(unit.Id);
                }

                for (int i = 0; i < catalog.Routes.Count; i++)
                {
                    RouteDefinition route = catalog.Routes[i];
                    if (route.RouteIndex > beforeRoutes && route.RouteIndex <= profile.CompletedRoutes)
                        report.UnlockedRoutes.Add(route.Id);
                }
            }

            profile.ProcessedRunIds.Add(outcome.RunId);
            profile.OpenRunId = string.Empty;
            profile.LastPlayedUtc = utc ?? string.Empty;
            report.Applied = true;
            report.CompletedRoutes = profile.CompletedRoutes;
            return report;
        }

        public static void SanitizeRoster(ProfileState profile, CatalogDocument catalog, int maxRoster)
        {
            if (profile.Roster == null)
                profile.Roster = new List<string>();
            var kept = new List<string>();
            for (int i = 0; i < profile.Roster.Count; i++)
            {
                string id = profile.Roster[i];
                UnitDefinition unit = FindUnit(catalog, id);
                if (unit == null || !UnitUnlocked(unit.UnlockAfterRoute, profile.CompletedRoutes))
                    continue;
                if (kept.Contains(id) || kept.Count >= maxRoster)
                    continue;
                kept.Add(id);
            }

            if (kept.Count == 0)
            {
                for (int i = 0; i < catalog.Units.Count && kept.Count < maxRoster; i++)
                {
                    if (catalog.Units[i].UnlockAfterRoute == 0)
                        kept.Add(catalog.Units[i].Id);
                }
            }

            profile.Roster = kept;
            for (int i = 0; i < profile.Units.Count; i++)
            {
                UnitProgress progress = profile.Units[i];
                if (progress.Rank < 1)
                    progress.Rank = 1;
                int maxRank = catalog.Balance != null && catalog.Balance.MaxPersistentRank > 0
                    ? catalog.Balance.MaxPersistentRank
                    : 10;
                if (progress.Rank > maxRank)
                    progress.Rank = maxRank;
                if (progress.Rank >= maxRank)
                    progress.Xp = 0;
            }
        }

        public static bool TryToggleRoster(ProfileState profile, CatalogDocument catalog, string unitId, int maxRoster)
        {
            UnitDefinition unit = FindUnit(catalog, unitId);
            if (unit == null || !UnitUnlocked(unit.UnlockAfterRoute, profile.CompletedRoutes))
                return false;
            if (profile.Roster.Contains(unitId))
            {
                if (profile.Roster.Count <= 1)
                    return false;
                profile.Roster.Remove(unitId);
                return true;
            }

            if (profile.Roster.Count >= maxRoster)
                return false;
            profile.Roster.Add(unitId);
            return true;
        }

        public static int RankOf(ProfileState profile, string unitId)
        {
            for (int i = 0; i < profile.Units.Count; i++)
            {
                if (profile.Units[i].Id == unitId)
                    return profile.Units[i].Rank < 1 ? 1 : profile.Units[i].Rank;
            }

            return 1;
        }

        public static int MedalOf(ProfileState profile, string routeId)
        {
            for (int i = 0; i < profile.Medals.Count; i++)
            {
                if (profile.Medals[i].RouteId == routeId)
                    return profile.Medals[i].Medal;
            }

            return 0;
        }

        static void SetMedal(ProfileState profile, string routeId, int medal)
        {
            for (int i = 0; i < profile.Medals.Count; i++)
            {
                if (profile.Medals[i].RouteId == routeId)
                {
                    profile.Medals[i].Medal = medal;
                    return;
                }
            }

            profile.Medals.Add(new RouteMedal { RouteId = routeId, Medal = medal });
        }

        static UnitProgress FindOrAdd(ProfileState profile, string unitId)
        {
            for (int i = 0; i < profile.Units.Count; i++)
            {
                if (profile.Units[i].Id == unitId)
                    return profile.Units[i];
            }

            var created = new UnitProgress { Id = unitId, Xp = 0, Rank = 1 };
            profile.Units.Add(created);
            return created;
        }

        static UnitDefinition FindUnit(CatalogDocument catalog, string id)
        {
            if (catalog == null)
                return null;
            for (int i = 0; i < catalog.Units.Count; i++)
            {
                if (catalog.Units[i].Id == id)
                    return catalog.Units[i];
            }

            return null;
        }
    }
}
