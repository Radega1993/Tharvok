using System;
using System.Collections.Generic;

namespace Umbral.Application.Catalog
{
    public static class CatalogLoader
    {
        public static readonly string[] ContentIds = { "balance", "units", "enemies", "routes" };

        public static bool TryLoad(IContentSource source, out CatalogDocument document, out string error)
        {
            document = null;
            if (source == null)
            {
                error = "Content source is null.";
                return false;
            }

            var texts = new Dictionary<string, string>();
            for (int i = 0; i < ContentIds.Length; i++)
            {
                string id = ContentIds[i];
                if (!source.TryRead(id, out string json, out string readError))
                {
                    error = readError;
                    return false;
                }

                texts.Add(id, json);
            }

            try
            {
                document = new CatalogDocument();
                var balance = JsonParser.Parse(texts["balance"]);
                var units = JsonParser.Parse(texts["units"]);
                var enemies = JsonParser.Parse(texts["enemies"]);
                var routes = JsonParser.Parse(texts["routes"]);
                document.Balance = ReadBalance(balance);
                document.SchemaVersion = document.Balance.SchemaVersion;
                document.Units = ReadItems(units, "units", ReadUnit);
                document.Enemies = ReadItems(enemies, "enemies", ReadEnemy);
                document.Routes = ReadItems(routes, "routes", ReadRoute);
                error = null;
                return true;
            }
            catch (Exception exception)
            {
                document = null;
                error = exception.Message;
                return false;
            }
        }

        static List<T> ReadItems<T>(JsonNode root, string label, Func<JsonNode, T> read)
        {
            var items = RequireArray(root, "items", label);
            var list = new List<T>(items.Count);
            for (int i = 0; i < items.Count; i++)
                list.Add(read(items[i]));
            return list;
        }

        static BalanceDefinition ReadBalance(JsonNode node)
        {
            var map = RequireObject(node, "balance");
            return new BalanceDefinition
            {
                SchemaVersion = RequireInt(map, "schemaVersion"),
                TickHz = RequireInt(map, "tickHz"),
                MaxBattleTier = RequireInt(map, "maxBattleTier"),
                BattleTierMultipliers = RequireNumberArray(map, "battleTierMultipliers"),
                BattleUpgradeCostMultipliers = RequireNumberArray(map, "battleUpgradeCostMultipliers"),
                SellRefundFraction = RequireNumber(map, "sellRefundFraction"),
                MaxPersistentRank = RequireInt(map, "maxPersistentRank"),
                PersistentDamagePerRank = RequireNumber(map, "persistentDamagePerRank"),
                XpPerWave = RequireInt(map, "xpPerWave"),
                XpRankBase = RequireInt(map, "xpRankBase"),
                XpRankIncrement = RequireInt(map, "xpRankIncrement"),
                MaxSpeedMultiplier = RequireInt(map, "maxSpeedMultiplier"),
                SlowCap = RequireNumber(map, "slowCap"),
                AuraCap = RequireNumber(map, "auraCap"),
                MinAttackIntervalSeconds = RequireNumber(map, "minAttackIntervalSeconds"),
                MaxActiveEnemies = RequireInt(map, "maxActiveEnemies"),
                MaxActiveProjectiles = RequireInt(map, "maxActiveProjectiles")
            };
        }

        static UnitDefinition ReadUnit(JsonNode node)
        {
            var map = RequireObject(node, "unit");
            return new UnitDefinition
            {
                Id = RequireString(map, "id"),
                SourceCardId = RequireString(map, "sourceCardId"),
                Name = RequireString(map, "name"),
                Race = RequireString(map, "race"),
                ClassName = RequireString(map, "className"),
                Portrait = RequireString(map, "portrait"),
                DeployCost = RequireNumber(map, "deployCost"),
                Damage = RequireNumber(map, "damage"),
                IntervalSeconds = RequireNumber(map, "intervalSeconds"),
                RangeTiles = RequireNumber(map, "rangeTiles"),
                DamageType = RequireString(map, "damageType"),
                TargetsAir = RequireBool(map, "targetsAir"),
                Effect = RequireString(map, "effect"),
                EffectMagnitude = RequireNumber(map, "effectMagnitude"),
                EffectSeconds = RequireNumber(map, "effectSeconds"),
                UnlockAfterRoute = RequireInt(map, "unlockAfterRoute"),
                Sprite = RequireString(map, "sprite")
            };
        }

        static EnemyDefinition ReadEnemy(JsonNode node)
        {
            var map = RequireObject(node, "enemy");
            return new EnemyDefinition
            {
                Id = RequireString(map, "id"),
                Name = RequireString(map, "name"),
                Hp = RequireNumber(map, "hp"),
                SpeedTilesPerSecond = RequireNumber(map, "speedTilesPerSecond"),
                PhysicalResist = RequireNumber(map, "physicalResist"),
                MagicResist = RequireNumber(map, "magicResist"),
                Air = RequireBool(map, "air"),
                GoldReward = RequireNumber(map, "goldReward"),
                LeakDamage = RequireNumber(map, "leakDamage"),
                Sprite = RequireString(map, "sprite")
            };
        }

        static RouteDefinition ReadRoute(JsonNode node)
        {
            var map = RequireObject(node, "route");
            var route = new RouteDefinition
            {
                Id = RequireString(map, "id"),
                Name = RequireString(map, "name"),
                RouteIndex = RequireInt(map, "routeIndex"),
                Width = RequireInt(map, "width"),
                Height = RequireInt(map, "height"),
                Terrain = RequireString(map, "terrain")
            };

            var path = RequireArray(map, "path", route.Id);
            for (int i = 0; i < path.Count; i++)
            {
                var point = RequireObject(path[i], "path point");
                route.Path.Add(new GridPoint
                {
                    X = RequireInt(point, "x"),
                    Y = RequireInt(point, "y")
                });
            }

            var slots = RequireArray(map, "slots", route.Id);
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = RequireObject(slots[i], "slot");
                route.Slots.Add(new SlotDefinition
                {
                    Id = RequireString(slot, "id"),
                    X = RequireInt(slot, "x"),
                    Y = RequireInt(slot, "y")
                });
            }

            var waves = RequireArray(map, "waves", route.Id);
            for (int i = 0; i < waves.Count; i++)
            {
                var waveNode = RequireObject(waves[i], "wave");
                var wave = new WaveDefinition
                {
                    Number = RequireInt(waveNode, "number"),
                    HpMultiplier = RequireNumber(waveNode, "hpMultiplier"),
                    ClearGold = RequireNumber(waveNode, "clearGold")
                };
                var groups = RequireArray(waveNode, "groups", route.Id + " wave " + wave.Number);
                for (int g = 0; g < groups.Count; g++)
                {
                    var group = RequireObject(groups[g], "group");
                    wave.Groups.Add(new WaveGroupDefinition
                    {
                        EnemyId = RequireString(group, "enemyId"),
                        Count = RequireInt(group, "count"),
                        IntervalSeconds = RequireNumber(group, "intervalSeconds"),
                        StartSeconds = RequireNumber(group, "startSeconds")
                    });
                }

                route.Waves.Add(wave);
            }

            route.StartingGold = RequireInt(map, "startingGold");
            route.BaseHp = RequireInt(map, "baseHp");
            route.MaxDeployed = RequireInt(map, "maxDeployed");
            route.MaxRoster = RequireInt(map, "maxRoster");
            return route;
        }

        static Dictionary<string, JsonNode> RequireObject(JsonNode node, string label)
        {
            if (node == null || !node.TryObject(out var map))
                throw new FormatException(label + " must be an object.");
            return map;
        }

        static List<JsonNode> RequireArray(JsonNode node, string key, string label)
        {
            var map = RequireObject(node, label);
            return RequireArray(map, key, label);
        }

        static List<JsonNode> RequireArray(Dictionary<string, JsonNode> map, string key, string label)
        {
            if (!map.TryGetValue(key, out var node) || node.Kind != JsonKind.Array || node.Array == null)
                throw new FormatException(label + " is missing array '" + key + "'.");
            return node.Array;
        }

        static string RequireString(Dictionary<string, JsonNode> map, string key)
        {
            if (!map.TryGetValue(key, out var node) || node.Kind != JsonKind.String)
                throw new FormatException("Missing string '" + key + "'.");
            return node.String ?? string.Empty;
        }

        static bool RequireBool(Dictionary<string, JsonNode> map, string key)
        {
            if (!map.TryGetValue(key, out var node) || node.Kind != JsonKind.Bool)
                throw new FormatException("Missing bool '" + key + "'.");
            return node.Bool;
        }

        static double RequireNumber(Dictionary<string, JsonNode> map, string key)
        {
            if (!map.TryGetValue(key, out var node) || node.Kind != JsonKind.Number)
                throw new FormatException("Missing number '" + key + "'.");
            return node.Number;
        }

        static int RequireInt(Dictionary<string, JsonNode> map, string key)
        {
            double number = RequireNumber(map, key);
            if (double.IsNaN(number) || double.IsInfinity(number) || Math.Abs(number - Math.Round(number)) > 1e-6)
                throw new FormatException("Field '" + key + "' must be an integer.");
            return (int)Math.Round(number);
        }

        static List<double> RequireNumberArray(Dictionary<string, JsonNode> map, string key)
        {
            if (!map.TryGetValue(key, out var node) || node.Kind != JsonKind.Array || node.Array == null)
                throw new FormatException("Missing array '" + key + "'.");
            var list = new List<double>(node.Array.Count);
            for (int i = 0; i < node.Array.Count; i++)
            {
                if (node.Array[i].Kind != JsonKind.Number)
                    throw new FormatException("Array '" + key + "' must contain numbers.");
                list.Add(node.Array[i].Number);
            }

            return list;
        }
    }
}
