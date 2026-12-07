using System;
using System.Collections.Generic;
using System.Globalization;
using Umbral.Application.Catalog;
using Umbral.Domain.Combat;

namespace Umbral.Application.BattleSession
{
    public static class SliceFixtureLoader
    {
        public static bool TryRead(string json, out string routeId, out List<WaveDefinition> waves, out string error)
        {
            routeId = null;
            waves = null;
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Fixture JSON is empty.";
                return false;
            }

            try
            {
                JsonNode root = JsonParser.Parse(json);
                if (!root.TryObject(out var map))
                    throw new FormatException("Fixture must be an object.");
                routeId = RequiredString(map, "routeId");
                if (!map.TryGetValue("waves", out JsonNode waveNode) || waveNode.Kind != JsonKind.Array || waveNode.Array == null)
                    throw new FormatException("Fixture is missing waves.");
                waves = new List<WaveDefinition>();
                for (int i = 0; i < waveNode.Array.Count; i++)
                    waves.Add(ReadWave(waveNode.Array[i]));
                error = null;
                return true;
            }
            catch (Exception exception)
            {
                error = exception.Message;
                return false;
            }
        }

        static WaveDefinition ReadWave(JsonNode node)
        {
            if (!node.TryObject(out var map))
                throw new FormatException("Wave must be an object.");
            var wave = new WaveDefinition
            {
                Number = RequiredInt(map, "number"),
                HpMultiplier = RequiredNumber(map, "hpMultiplier"),
                ClearGold = RequiredNumber(map, "clearGold")
            };
            if (!map.TryGetValue("groups", out JsonNode groups) || groups.Kind != JsonKind.Array || groups.Array == null)
                throw new FormatException("Wave " + wave.Number + " is missing groups.");
            for (int i = 0; i < groups.Array.Count; i++)
            {
                if (!groups.Array[i].TryObject(out var group))
                    throw new FormatException("Wave group must be an object.");
                wave.Groups.Add(new WaveGroupDefinition
                {
                    EnemyId = RequiredString(group, "enemyId"),
                    Count = RequiredInt(group, "count"),
                    IntervalSeconds = RequiredNumber(group, "intervalSeconds"),
                    StartSeconds = RequiredNumber(group, "startSeconds")
                });
            }

            return wave;
        }

        static string RequiredString(Dictionary<string, JsonNode> map, string key)
        {
            if (!map.TryGetValue(key, out JsonNode node) || node.Kind != JsonKind.String || string.IsNullOrEmpty(node.String))
                throw new FormatException("Missing string '" + key + "'.");
            return node.String;
        }

        static double RequiredNumber(Dictionary<string, JsonNode> map, string key)
        {
            if (!map.TryGetValue(key, out JsonNode node) || node.Kind != JsonKind.Number)
                throw new FormatException("Missing number '" + key + "'.");
            return node.Number;
        }

        static int RequiredInt(Dictionary<string, JsonNode> map, string key)
        {
            double number = RequiredNumber(map, key);
            if (Math.Abs(number - Math.Round(number)) > 1e-6)
                throw new FormatException("Field '" + key + "' must be an integer.");
            return (int)Math.Round(number, MidpointRounding.AwayFromZero);
        }
    }

    public static class BattleCatalog
    {
        public static BattleSimulation Create(
            CatalogDocument catalog,
            string routeId,
            IList<WaveDefinition> waves,
            IList<string> rosterIds,
            IDictionary<string, int> ranks,
            int seed,
            string runId,
            int completedRoutes = 0,
            IList<EnemyDefinition> extraEnemies = null,
            PathCourse course = null,
            SlotSpec[] layoutSlots = null)
        {
            if (catalog == null)
                throw new ArgumentNullException(nameof(catalog));
            RouteDefinition route = null;
            for (int i = 0; i < catalog.Routes.Count; i++)
            {
                if (catalog.Routes[i].Id == routeId)
                {
                    route = catalog.Routes[i];
                    break;
                }
            }

            if (route == null)
                throw new InvalidOperationException("Route '" + routeId + "' is missing.");
            if (rosterIds == null || rosterIds.Count == 0)
                throw new InvalidOperationException("Roster is empty.");
            if (rosterIds.Count > route.MaxRoster)
                throw new InvalidOperationException("Roster exceeds the route limit.");

            var seen = new HashSet<string>();
            var roster = new string[rosterIds.Count];
            var specs = new List<UnitSpec>();
            for (int i = 0; i < rosterIds.Count; i++)
            {
                string id = rosterIds[i];
                if (!seen.Add(id))
                    throw new InvalidOperationException("Roster repeats '" + id + "'.");
                UnitDefinition unit = FindUnit(catalog, id);
                if (unit == null)
                    throw new InvalidOperationException("Unknown unit '" + id + "'.");
                if (unit.UnlockAfterRoute > completedRoutes)
                    throw new InvalidOperationException("Unit '" + id + "' is locked for this slice.");
                roster[i] = id;
                specs.Add(ToUnit(unit));
            }

            var enemyDefs = new List<EnemyDefinition>();
            for (int i = 0; i < catalog.Enemies.Count; i++)
                enemyDefs.Add(catalog.Enemies[i]);
            if (extraEnemies != null)
            {
                for (int i = 0; i < extraEnemies.Count; i++)
                {
                    EnemyDefinition extra = extraEnemies[i];
                    if (extra == null || string.IsNullOrEmpty(extra.Id))
                        continue;
                    int found = -1;
                    for (int e = 0; e < enemyDefs.Count; e++)
                    {
                        if (enemyDefs[e].Id == extra.Id)
                        {
                            found = e;
                            break;
                        }
                    }

                    if (found >= 0)
                        enemyDefs[found] = extra;
                    else
                        enemyDefs.Add(extra);
                }
            }

            var enemies = new EnemySpec[enemyDefs.Count];
            for (int i = 0; i < enemyDefs.Count; i++)
                enemies[i] = ToEnemy(enemyDefs[i]);

            SlotSpec[] slots = layoutSlots;
            if (slots == null)
            {
                slots = new SlotSpec[route.Slots.Count];
                for (int i = 0; i < route.Slots.Count; i++)
                {
                    slots[i] = new SlotSpec
                    {
                        Id = route.Slots[i].Id,
                        X = route.Slots[i].X,
                        Y = route.Slots[i].Y
                    };
                }
            }

            if (course == null)
            {
                var xs = new int[route.Path.Count];
                var ys = new int[route.Path.Count];
                for (int i = 0; i < route.Path.Count; i++)
                {
                    xs[i] = route.Path[i].X;
                    ys[i] = route.Path[i].Y;
                }

                course = new PathCourse(xs, ys);
            }

            var plans = new WaveSpec[waves == null ? 0 : waves.Count];
            for (int i = 0; i < plans.Length; i++)
                plans[i] = ToWave(waves[i]);

            var rules = ToRules(catalog.Balance, route);
            var simulation = new BattleSimulation(
                rules,
                course,
                slots,
                specs.ToArray(),
                enemies,
                plans,
                roster,
                route.StartingGold,
                route.BaseHp,
                seed,
                runId);
            if (ranks != null)
            {
                foreach (KeyValuePair<string, int> pair in ranks)
                    simulation.SetRank(pair.Key, pair.Value);
            }

            return simulation;
        }

        static BattleRules ToRules(BalanceDefinition balance, RouteDefinition route)
        {
            var rules = new BattleRules
            {
                MaxDeployed = route.MaxDeployed,
                MaxBattleTier = balance.MaxBattleTier,
                SellRefundFraction = balance.SellRefundFraction,
                PersistentDamagePerRank = balance.PersistentDamagePerRank,
                SlowCap = balance.SlowCap,
                AuraCap = balance.AuraCap,
                MinAttackIntervalSeconds = balance.MinAttackIntervalSeconds,
                MaxActiveEnemies = balance.MaxActiveEnemies,
                TickHz = balance.TickHz
            };
            if (balance.BattleTierMultipliers != null && balance.BattleTierMultipliers.Count > 0)
                rules.TierMultipliers = balance.BattleTierMultipliers.ToArray();
            if (balance.BattleUpgradeCostMultipliers != null && balance.BattleUpgradeCostMultipliers.Count > 0)
                rules.UpgradeCostMultipliers = balance.BattleUpgradeCostMultipliers.ToArray();
            return rules;
        }

        static UnitSpec ToUnit(UnitDefinition unit)
        {
            return new UnitSpec
            {
                Id = unit.Id,
                DeployCost = BattleMath.Whole(unit.DeployCost, unit.Id + " cost"),
                Damage = unit.Damage,
                IntervalSeconds = unit.IntervalSeconds,
                RangeTiles = unit.RangeTiles,
                DamageKind = ParseDamage(unit.DamageType),
                TargetsAir = unit.TargetsAir,
                Effect = ParseEffect(unit.Effect),
                EffectMagnitude = unit.EffectMagnitude,
                EffectSeconds = unit.EffectSeconds
            };
        }

        static EnemySpec ToEnemy(EnemyDefinition enemy)
        {
            return new EnemySpec
            {
                Id = enemy.Id,
                Hp = enemy.Hp,
                SpeedTilesPerSecond = enemy.SpeedTilesPerSecond,
                PhysicalResist = enemy.PhysicalResist,
                MagicResist = enemy.MagicResist,
                Air = enemy.Air,
                GoldReward = BattleMath.Whole(enemy.GoldReward, enemy.Id + " reward"),
                LeakDamage = BattleMath.Whole(enemy.LeakDamage, enemy.Id + " leak"),
                Boss = enemy.Boss,
                Elite = enemy.Elite,
                Traits = enemy.Traits == null ? new FoeTrait[0] : enemy.Traits.ToArray()
            };
        }

        static WaveSpec ToWave(WaveDefinition wave)
        {
            var groups = new SpawnGroupSpec[wave.Groups.Count];
            for (int i = 0; i < wave.Groups.Count; i++)
            {
                groups[i] = new SpawnGroupSpec
                {
                    EnemyId = wave.Groups[i].EnemyId,
                    Count = wave.Groups[i].Count,
                    IntervalSeconds = wave.Groups[i].IntervalSeconds,
                    StartSeconds = wave.Groups[i].StartSeconds,
                    BountyGold = wave.Groups[i].BountyGold
                };
            }

            return new WaveSpec
            {
                Number = wave.Number,
                HpMultiplier = wave.HpMultiplier,
                SpeedMultiplier = wave.SpeedMultiplier <= 0d ? 1d : wave.SpeedMultiplier,
                CeilHealth = wave.CeilHealth,
                ClearGold = BattleMath.Whole(wave.ClearGold, "clear gold"),
                Groups = groups
            };
        }

        static UnitDefinition FindUnit(CatalogDocument catalog, string id)
        {
            for (int i = 0; i < catalog.Units.Count; i++)
            {
                if (catalog.Units[i].Id == id)
                    return catalog.Units[i];
            }

            return null;
        }

        static DamageKind ParseDamage(string value)
        {
            if (value == "physical")
                return DamageKind.Physical;
            if (value == "magic")
                return DamageKind.Magic;
            if (value == "none")
                return DamageKind.None;
            throw new InvalidOperationException("Unknown damage type '" + value + "'.");
        }

        static UnitEffect ParseEffect(string value)
        {
            if (value == "none")
                return UnitEffect.None;
            if (value == "splash")
                return UnitEffect.Splash;
            if (value == "slow")
                return UnitEffect.Slow;
            if (value == "hasteAura")
                return UnitEffect.HasteAura;
            if (value == "damageAura")
                return UnitEffect.DamageAura;
            throw new InvalidOperationException("Unknown effect '" + value + "'.");
        }
    }
}
