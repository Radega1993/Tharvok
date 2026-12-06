using System;
using System.Collections.Generic;
using Umbral.Domain;

namespace Umbral.Application.Catalog
{
    public static class CatalogValidator
    {
        static readonly HashSet<string> Effects = new HashSet<string>
        {
            "none", "splash", "slow", "hasteAura", "damageAura"
        };

        static readonly HashSet<string> DamageTypes = new HashSet<string>
        {
            "physical", "magic", "none"
        };

        static readonly string[] RequiredAudio =
        {
            "click", "place", "hit", "kill", "upgrade", "wave", "victory", "defeat"
        };

        public static CatalogReport Validate(CatalogDocument document, AssetPresence assets)
        {
            var report = new CatalogReport();
            if (document == null)
            {
                report.Add("Catalog document is null.");
                return report;
            }

            ValidateBalance(document.Balance, report);
            var enemyIds = ValidateEnemies(document, assets, report);
            var unitIds = ValidateUnits(document, assets, report);
            ValidateRoutes(document, enemyIds, report);
            ValidateAudio(assets, report);
            if (unitIds.Count == 0)
                report.Add("Catalog has no units.");
            return report;
        }

        static void ValidateBalance(BalanceDefinition balance, CatalogReport report)
        {
            if (balance == null)
            {
                report.Add("balance is missing.");
                return;
            }

            if (balance.SchemaVersion != 1)
                report.Add("balance.schemaVersion must be 1.");
            if (balance.TickHz != TimeQuantizer.TickHz)
                report.Add("balance.tickHz must be " + TimeQuantizer.TickHz + ".");
            if (balance.MaxBattleTier != 3)
                report.Add("balance.maxBattleTier must be 3.");
            if (balance.BattleTierMultipliers.Count != balance.MaxBattleTier)
                report.Add("battleTierMultipliers length must match maxBattleTier.");
            else if (Math.Abs(balance.BattleTierMultipliers[0] - 1d) > 1e-9)
                report.Add("battleTierMultipliers[0] must be 1.");
            if (balance.BattleUpgradeCostMultipliers.Count != Math.Max(0, balance.MaxBattleTier - 1))
                report.Add("battleUpgradeCostMultipliers must contain one entry per upgrade.");
            RequireRange(report, "sellRefundFraction", balance.SellRefundFraction, 0d, 1d, exclusiveMin: true);
            if (balance.MaxPersistentRank != 10)
                report.Add("maxPersistentRank must be 10.");
            if (balance.PersistentDamagePerRank <= 0d || balance.PersistentDamagePerRank > 0.1d)
                report.Add("persistentDamagePerRank is outside the seed range.");
            if (balance.XpPerWave <= 0)
                report.Add("xpPerWave must be positive.");
            if (balance.XpRankBase <= 0 || balance.XpRankIncrement <= 0)
                report.Add("XP rank thresholds must be positive.");
            if (balance.MaxSpeedMultiplier != 2)
                report.Add("maxSpeedMultiplier must be 2.");
            RequireRange(report, "slowCap", balance.SlowCap, 0d, 1d, exclusiveMin: true);
            RequireRange(report, "auraCap", balance.AuraCap, 0d, 1d, exclusiveMin: true);
            if (balance.MinAttackIntervalSeconds <= 0d)
                report.Add("minAttackIntervalSeconds must be positive.");
            if (balance.MaxActiveEnemies != 180)
                report.Add("maxActiveEnemies must be 180.");
            if (balance.MaxActiveProjectiles != 128)
                report.Add("maxActiveProjectiles must be 128.");
        }

        static HashSet<string> ValidateUnits(CatalogDocument document, AssetPresence assets, CatalogReport report)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var balance = document.Balance;
            for (int i = 0; i < document.Units.Count; i++)
            {
                var unit = document.Units[i];
                string label = "unit[" + i + "]";
                if (unit == null)
                {
                    report.Add(label + " is null.");
                    continue;
                }

                if (!IsToken(unit.Id) || !ids.Add(unit.Id))
                    report.Add(label + " has a missing or duplicate id '" + unit.Id + "'.");
                label = "unit:" + unit.Id;
                RequireText(report, label + ".sourceCardId", unit.SourceCardId);
                RequireText(report, label + ".name", unit.Name);
                RequireText(report, label + ".race", unit.Race);
                RequireText(report, label + ".className", unit.ClassName);
                RequireText(report, label + ".portrait", unit.Portrait);
                RequireText(report, label + ".sprite", unit.Sprite);
                if (unit.DeployCost <= 0d || !IsWhole(unit.DeployCost))
                    report.Add(label + ".deployCost must be a positive integer.");
                if (unit.Damage < 0d)
                    report.Add(label + ".damage must be >= 0.");
                if (balance != null && unit.IntervalSeconds < balance.MinAttackIntervalSeconds)
                    report.Add(label + ".intervalSeconds is below minAttackIntervalSeconds.");
                if (unit.RangeTiles <= 0d)
                    report.Add(label + ".rangeTiles must be > 0.");
                if (!DamageTypes.Contains(unit.DamageType ?? string.Empty))
                    report.Add(label + ".damageType is not a known value.");
                if (unit.Damage <= 0d && unit.DamageType != "none")
                    report.Add(label + " has no damage but damageType is not none.");
                if (unit.Damage > 0d && unit.DamageType == "none")
                    report.Add(label + " deals damage with damageType none.");
                if (!Effects.Contains(unit.Effect ?? string.Empty))
                    report.Add(label + ".effect is not a known value.");
                ValidateEffect(report, label, unit, balance);
                if (unit.UnlockAfterRoute < 0 || (document.Routes.Count > 0 && unit.UnlockAfterRoute > document.Routes.Count))
                    report.Add(label + ".unlockAfterRoute is outside the campaign.");
                if (assets != null && assets.RequireFiles)
                {
                    if (!assets.UnitSprites.Contains(unit.Sprite ?? string.Empty))
                        report.Add(label + " sprite '" + unit.Sprite + "' is missing.");
                    if (!assets.Portraits.Contains(unit.Portrait ?? string.Empty))
                        report.Add(label + " portrait '" + unit.Portrait + "' is missing.");
                }
            }

            return ids;
        }

        static void ValidateEffect(CatalogReport report, string label, UnitDefinition unit, BalanceDefinition balance)
        {
            if (unit.Effect == "none")
            {
                if (unit.EffectMagnitude != 0d || unit.EffectSeconds != 0d)
                    report.Add(label + " effect none must have zero magnitude and duration.");
                return;
            }

            if (unit.EffectMagnitude <= 0d)
                report.Add(label + ".effectMagnitude must be > 0.");
            if (unit.Effect == "slow")
            {
                if (unit.EffectSeconds <= 0d)
                    report.Add(label + ".effectSeconds must be > 0 for slow.");
                if (balance != null && unit.EffectMagnitude > balance.SlowCap + 1e-9)
                    report.Add(label + " slow exceeds slowCap.");
            }
            else if (unit.Effect == "hasteAura" || unit.Effect == "damageAura")
            {
                if (balance != null && unit.EffectMagnitude > balance.AuraCap + 1e-9)
                    report.Add(label + " aura exceeds auraCap.");
                if (unit.Damage != 0d)
                    report.Add(label + " aura unit must not deal direct damage.");
            }
        }

        static HashSet<string> ValidateEnemies(CatalogDocument document, AssetPresence assets, CatalogReport report)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < document.Enemies.Count; i++)
            {
                var enemy = document.Enemies[i];
                string label = "enemy[" + i + "]";
                if (enemy == null)
                {
                    report.Add(label + " is null.");
                    continue;
                }

                if (!IsToken(enemy.Id) || !ids.Add(enemy.Id))
                    report.Add(label + " has a missing or duplicate id '" + enemy.Id + "'.");
                label = "enemy:" + enemy.Id;
                RequireText(report, label + ".name", enemy.Name);
                RequireText(report, label + ".sprite", enemy.Sprite);
                if (enemy.Hp <= 0d)
                    report.Add(label + ".hp must be > 0.");
                if (enemy.SpeedTilesPerSecond <= 0d)
                    report.Add(label + ".speedTilesPerSecond must be > 0.");
                RequireRange(report, label + ".physicalResist", enemy.PhysicalResist, 0d, 0.90d, exclusiveMin: false);
                RequireRange(report, label + ".magicResist", enemy.MagicResist, 0d, 0.90d, exclusiveMin: false);
                if (enemy.GoldReward < 0d || !IsWhole(enemy.GoldReward))
                    report.Add(label + ".goldReward must be a non-negative integer.");
                if (enemy.LeakDamage <= 0d || !IsWhole(enemy.LeakDamage))
                    report.Add(label + ".leakDamage must be a positive integer.");
                if (assets != null && assets.RequireFiles && !assets.EnemySprites.Contains(enemy.Sprite ?? string.Empty))
                    report.Add(label + " sprite '" + enemy.Sprite + "' is missing.");
            }

            return ids;
        }

        static void ValidateRoutes(CatalogDocument document, HashSet<string> enemyIds, CatalogReport report)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var indexes = new HashSet<int>();
            var enemiesById = new Dictionary<string, EnemyDefinition>(StringComparer.Ordinal);
            for (int i = 0; i < document.Enemies.Count; i++)
            {
                if (document.Enemies[i] != null && !string.IsNullOrEmpty(document.Enemies[i].Id))
                    enemiesById[document.Enemies[i].Id] = document.Enemies[i];
            }

            for (int i = 0; i < document.Routes.Count; i++)
            {
                var route = document.Routes[i];
                if (route == null)
                {
                    report.Add("route[" + i + "] is null.");
                    continue;
                }

                string label = "route:" + route.Id;
                if (!IsToken(route.Id) || !ids.Add(route.Id))
                    report.Add(label + " has a missing or duplicate id.");
                RequireText(report, label + ".name", route.Name);
                RequireText(report, label + ".terrain", route.Terrain);
                if (!indexes.Add(route.RouteIndex))
                    report.Add(label + " duplicates routeIndex " + route.RouteIndex + ".");
                if (route.Width != 20 || route.Height != 12)
                    report.Add(label + " must be 20x12.");
                if (route.Path.Count < 2)
                {
                    report.Add(label + " path needs at least two waypoints.");
                    continue;
                }

                if (route.Path[0].X != 0 || route.Path[route.Path.Count - 1].X != route.Width - 1)
                    report.Add(label + " path must enter at x=0 and exit at x=width-1.");

                var occupied = new HashSet<long>();
                for (int p = 0; p < route.Path.Count; p++)
                {
                    var point = route.Path[p];
                    if (!InBounds(route, point.X, point.Y))
                        report.Add(label + " waypoint is outside the map.");
                }

                for (int p = 0; p < route.Path.Count - 1; p++)
                {
                    var a = route.Path[p];
                    var b = route.Path[p + 1];
                    bool sameX = a.X == b.X;
                    bool sameY = a.Y == b.Y;
                    if (sameX == sameY)
                    {
                        report.Add(label + " segment " + p + " is not orthogonal.");
                        continue;
                    }

                    int x0 = Math.Min(a.X, b.X);
                    int x1 = Math.Max(a.X, b.X);
                    int y0 = Math.Min(a.Y, b.Y);
                    int y1 = Math.Max(a.Y, b.Y);
                    for (int x = x0; x <= x1; x++)
                    for (int y = y0; y <= y1; y++)
                    {
                        if (!InBounds(route, x, y))
                            report.Add(label + " path cell " + x + "," + y + " is outside the map.");
                        occupied.Add(Key(x, y));
                    }
                }

                var slotIds = new HashSet<string>(StringComparer.Ordinal);
                var slotCells = new HashSet<long>();
                if (route.Slots.Count == 0)
                    report.Add(label + " has no slots.");
                for (int s = 0; s < route.Slots.Count; s++)
                {
                    var slot = route.Slots[s];
                    if (slot == null || !IsToken(slot.Id) || !slotIds.Add(slot.Id))
                    {
                        report.Add(label + " has a missing or duplicate slot id.");
                        continue;
                    }

                    if (!InBounds(route, slot.X, slot.Y))
                        report.Add(label + " slot " + slot.Id + " is outside the map.");
                    long cell = Key(slot.X, slot.Y);
                    if (!slotCells.Add(cell))
                        report.Add(label + " slot " + slot.Id + " duplicates a cell.");
                    if (occupied.Contains(cell))
                        report.Add(label + " slot " + slot.Id + " blocks the path.");
                }

                if (route.Waves.Count != 15)
                    report.Add(label + " must contain 15 waves.");
                for (int w = 0; w < route.Waves.Count; w++)
                {
                    var wave = route.Waves[w];
                    if (wave == null || wave.Number != w + 1)
                    {
                        report.Add(label + " wave order must be 1..15.");
                        continue;
                    }

                    if (wave.HpMultiplier <= 0d)
                        report.Add(label + " wave " + wave.Number + " hpMultiplier must be > 0.");
                    if (wave.ClearGold < 0d)
                        report.Add(label + " wave " + wave.Number + " clearGold must be >= 0.");
                    if (wave.Groups.Count == 0)
                        report.Add(label + " wave " + wave.Number + " has no groups.");

                    double strongest = 0d;
                    for (int g = 0; g < wave.Groups.Count; g++)
                    {
                        var group = wave.Groups[g];
                        string groupLabel = label + " wave " + wave.Number + " group " + g;
                        if (group == null)
                        {
                            report.Add(groupLabel + " is null.");
                            continue;
                        }

                        if (string.IsNullOrEmpty(group.EnemyId) || !enemyIds.Contains(group.EnemyId))
                            report.Add(groupLabel + " references missing enemy '" + group.EnemyId + "'.");
                        if (group.Count <= 0)
                            report.Add(groupLabel + " count must be > 0.");
                        if (group.IntervalSeconds <= 0d)
                            report.Add(groupLabel + " intervalSeconds must be > 0.");
                        if (group.StartSeconds < 0d)
                            report.Add(groupLabel + " startSeconds must be >= 0.");
                        if (enemiesById.TryGetValue(group.EnemyId ?? string.Empty, out var enemy) && enemy.Hp > strongest)
                            strongest = enemy.Hp;
                    }

                    if ((wave.Number == 10 || wave.Number == 15) && strongest < 600d)
                        report.Add(label + " wave " + wave.Number + " is missing a boss-scale enemy.");
                }
            }
        }

        static void ValidateAudio(AssetPresence assets, CatalogReport report)
        {
            if (assets == null || !assets.RequireFiles)
                return;

            for (int i = 0; i < RequiredAudio.Length; i++)
            {
                string id = RequiredAudio[i];
                if (!assets.AudioIds.Contains(id))
                    report.Add("audio '" + id + "' is missing.");
                else if (assets.AudioErrors.TryGetValue(id, out string audioError))
                    report.Add("audio '" + id + "': " + audioError);
            }
        }

        static void RequireText(CatalogReport report, string label, string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                report.Add(label + " is empty.");
        }

        static void RequireRange(CatalogReport report, string label, double value, double min, double max, bool exclusiveMin)
        {
            bool below = exclusiveMin ? value <= min : value < min;
            if (below || value > max || double.IsNaN(value))
                report.Add(label + " is outside [" + min.ToString("0.##") + ", " + max.ToString("0.##") + "].");
        }

        static bool InBounds(RouteDefinition route, int x, int y)
        {
            return x >= 0 && y >= 0 && x < route.Width && y < route.Height;
        }

        static long Key(int x, int y)
        {
            return ((long)x << 32) | (uint)y;
        }

        static bool IsWhole(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value) && Math.Abs(value - Math.Round(value)) <= 1e-6;
        }

        static bool IsToken(string value)
        {
            if (string.IsNullOrEmpty(value))
                return false;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                bool ok = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_';
                if (!ok)
                    return false;
            }

            return true;
        }
    }
}
