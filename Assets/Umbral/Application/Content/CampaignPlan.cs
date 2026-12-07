using System;
using System.Collections.Generic;
using System.Globalization;
using Umbral.Application.Catalog;

namespace Umbral.Application.Content
{
    /// <summary>
    /// Explicit 300-wave campaign. Preview numbers are checked, not applied a second time.
    /// </summary>
    public static class CampaignPlan
    {
        public const string ContentVersion = "THARVOK_1.1_campaign_001";

        static readonly List<EnemyDefinition> EnemyList = new List<EnemyDefinition>();
        static readonly Dictionary<string, RoutePlan> Routes = new Dictionary<string, RoutePlan>();
        static readonly Dictionary<string, double> BaseHp = new Dictionary<string, double>();

        public static bool IsLoaded { get; private set; }
        public static int ScheduledSpawns { get; private set; }
        public static int AdditionalSummons { get; private set; }

        public static bool TryLoad(string json, out string error)
        {
            IsLoaded = false;
            EnemyList.Clear();
            Routes.Clear();
            BaseHp.Clear();
            ScheduledSpawns = 0;
            AdditionalSummons = 0;
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "empty campaign";
                return false;
            }

            JsonNode root;
            try
            {
                root = JsonParser.Parse(json);
            }
            catch (FormatException ex)
            {
                error = ex.Message;
                return false;
            }

            if (Text(root, "contentVersion") != ContentVersion)
            {
                error = "contentVersion";
                return false;
            }

            JsonNode enemies = root.Get("enemyCatalog");
            if (enemies == null || enemies.Array == null)
            {
                error = "enemyCatalog";
                return false;
            }

            var seen = new HashSet<string>();
            for (int i = 0; i < enemies.Array.Count; i++)
            {
                JsonNode row = enemies.Array[i];
                string id = Text(row, "id");
                if (string.IsNullOrEmpty(id) || !seen.Add(id))
                {
                    error = "duplicate enemy " + id;
                    return false;
                }

                double hp = Num(row, "baseHp");
                BaseHp[id] = hp;
                EnemyList.Add(new EnemyDefinition
                {
                    Id = id,
                    Name = Text(row, "name"),
                    Hp = hp,
                    SpeedTilesPerSecond = Num(row, "baseSpeed"),
                    PhysicalResist = Num(row, "physicalResistance") / 100d,
                    MagicResist = Num(row, "magicalResistance") / 100d,
                    Air = Text(row, "movement") == "air",
                    GoldReward = 0d,
                    LeakDamage = Num(row, "gateDamage"),
                    Sprite = id,
                    Boss = Text(row, "rank") == "boss",
                    Elite = Text(row, "rank") == "elite",
                    Traits = FoeTraitReader.Read(row.Get("effects"))
                });
            }

            JsonNode routes = root.Get("routes");
            if (routes == null || routes.Array == null || routes.Array.Count != 3)
            {
                error = "routes";
                return false;
            }

            for (int r = 0; r < routes.Array.Count; r++)
            {
                JsonNode route = routes.Array[r];
                string routeId = Text(route, "routeId");
                JsonNode waves = route.Get("waves");
                if (waves == null || waves.Array == null || waves.Array.Count != 100)
                {
                    error = routeId + " waves";
                    return false;
                }

                var plan = new RoutePlan
                {
                    Id = routeId,
                    RequiredStars = (int)Num(route, "requiredStars")
                };
                for (int w = 0; w < waves.Array.Count; w++)
                {
                    if (!ReadWave(routeId, waves.Array[w], w + 1, plan, out error))
                        return false;
                }

                Routes[routeId] = plan;
            }

            if (ScheduledSpawns != 1672 * 3)
            {
                error = "scheduled " + ScheduledSpawns.ToString(CultureInfo.InvariantCulture);
                return false;
            }

            IsLoaded = true;
            error = null;
            return true;
        }

        public static int RequiredStars(string routeId)
        {
            if (!IsLoaded || string.IsNullOrEmpty(routeId) || !Routes.TryGetValue(routeId, out RoutePlan plan))
                return 0;
            return plan.RequiredStars;
        }

        public static List<WaveDefinition> Waves(string routeId)
        {
            if (!IsLoaded || !Routes.TryGetValue(routeId ?? string.Empty, out RoutePlan plan))
                return null;
            return plan.Waves;
        }

        public static List<EnemyDefinition> Enemies()
        {
            return EnemyList;
        }

        public static string Debut(string routeId, int waveNumber)
        {
            if (!Routes.TryGetValue(routeId ?? string.Empty, out RoutePlan plan))
                return string.Empty;
            int index = waveNumber - 1;
            if (index < 0 || index >= plan.Debut.Count)
                return string.Empty;
            return plan.Debut[index] ?? string.Empty;
        }

        public static bool GrantsStar(string routeId, int waveNumber)
        {
            return Flag(routeId, waveNumber, true);
        }

        public static bool IsCheckpoint(string routeId, int waveNumber)
        {
            return Flag(routeId, waveNumber, false);
        }

        public static string Threat(string routeId, int waveNumber)
        {
            if (!Routes.TryGetValue(routeId ?? string.Empty, out RoutePlan plan))
                return string.Empty;
            int index = waveNumber - 1;
            if (index < 0 || index >= plan.Waves.Count)
                return string.Empty;
            WaveDefinition wave = plan.Waves[index];
            string threat = string.Empty;
            for (int i = 0; i < wave.Groups.Count; i++)
            {
                string id = wave.Groups[i].EnemyId ?? string.Empty;
                if (id == "siege" || id == "boss_fanal" || id == "boss_basalt")
                    return "boss";
                if (id.StartsWith("mini_", System.StringComparison.Ordinal))
                    threat = "mini";
            }

            return threat;
        }

        public static int GoldTotal(string routeId)
        {
            if (!Routes.TryGetValue(routeId ?? string.Empty, out RoutePlan plan))
                return 0;
            return plan.Gold;
        }

        public static int SpawnTotal(string routeId)
        {
            if (!Routes.TryGetValue(routeId ?? string.Empty, out RoutePlan plan))
                return 0;
            return plan.Spawns;
        }

        public static int SummonTotal(string routeId)
        {
            if (!Routes.TryGetValue(routeId ?? string.Empty, out RoutePlan plan))
                return 0;
            return plan.Summons;
        }

        public static int BossHp(string routeId)
        {
            if (!Routes.TryGetValue(routeId ?? string.Empty, out RoutePlan plan) || plan.Waves.Count < 100)
                return 0;
            WaveDefinition wave = plan.Waves[99];
            if (wave.Groups.Count != 1)
                return 0;
            double hp = BaseHp.TryGetValue(wave.Groups[0].EnemyId, out double baseHp) ? baseHp : 0d;
            return (int)Math.Ceiling(hp * wave.HpMultiplier - 1e-9d);
        }

        static bool ReadWave(string routeId, JsonNode node, int expected, RoutePlan plan, out string error)
        {
            error = null;
            int number = (int)Num(node, "wave");
            if (number != expected)
            {
                error = routeId + " wave " + number.ToString(CultureInfo.InvariantCulture);
                return false;
            }

            JsonNode spawns = node.Get("spawns");
            int count = (int)Num(node, "spawnCount");
            if (spawns == null || spawns.Array == null || spawns.Array.Count != count)
            {
                error = routeId + " spawns " + number.ToString(CultureInfo.InvariantCulture);
                return false;
            }

            double hpScale = Num(node, "hpMultiplier");
            double speedScale = Num(node, "speedMultiplier");
            if (speedScale <= 0d)
                speedScale = 1d;
            var wave = new WaveDefinition
            {
                Number = number,
                HpMultiplier = hpScale,
                SpeedMultiplier = speedScale,
                CeilHealth = true
            };
            int bounty = 0;
            int hp = 0;
            int previous = -1;
            for (int i = 0; i < spawns.Array.Count; i++)
            {
                JsonNode spawn = spawns.Array[i];
                string enemyId = Text(spawn, "enemyId");
                if (!BaseHp.ContainsKey(enemyId))
                {
                    error = "unknown " + enemyId;
                    return false;
                }

                int at = (int)Num(spawn, "atMs");
                if (i == 0 && at != 0)
                {
                    error = routeId + " first spawn " + number.ToString(CultureInfo.InvariantCulture);
                    return false;
                }

                if (at < previous)
                {
                    error = routeId + " order " + number.ToString(CultureInfo.InvariantCulture);
                    return false;
                }

                previous = at;
                int gold = (int)Num(spawn, "bountyGold");
                bounty += gold;
                hp += (int)Math.Ceiling(BaseHp[enemyId] * hpScale - 1e-9d);
                wave.Groups.Add(new WaveGroupDefinition
                {
                    EnemyId = enemyId,
                    Count = 1,
                    IntervalSeconds = 0d,
                    StartSeconds = at / 1000d,
                    BountyGold = gold
                });
            }

            JsonNode preview = node.Get("preview");
            int clear = (int)Num(preview, "clearBonusGold") + (int)Num(preview, "bossClearBonusGold");
            int maxGold = (int)Num(preview, "maxGold");
            int previewHp = (int)Num(preview, "baseHpTotal");
            if (bounty + clear != maxGold || hp != previewHp)
            {
                error = routeId + " preview " + number.ToString(CultureInfo.InvariantCulture);
                return false;
            }

            wave.ClearGold = clear;
            plan.Waves.Add(wave);
            plan.Gold += maxGold;
            plan.Spawns += count;
            plan.Summons += (int)Num(preview, "maxAdditionalSummons");
            ScheduledSpawns += count;
            AdditionalSummons += (int)Num(preview, "maxAdditionalSummons");
            bool star = Num(node, "firstClearStar") > 0d;
            plan.Star.Add(star);
            plan.Checkpoint.Add(Bool(node, "checkpointAfterClear"));
            plan.Debut.Add(Join(node.Get("newEnemyIds")));
            if (number == 100 && (count != 1 || star == false))
            {
                error = routeId + " boss";
                return false;
            }

            return true;
        }

        static bool Flag(string routeId, int waveNumber, bool star)
        {
            if (!Routes.TryGetValue(routeId ?? string.Empty, out RoutePlan plan))
                return false;
            int index = waveNumber - 1;
            if (index < 0 || index >= plan.Star.Count)
                return false;
            return star ? plan.Star[index] : plan.Checkpoint[index];
        }

        static string Join(JsonNode node)
        {
            if (node == null || node.Array == null || node.Array.Count == 0)
                return string.Empty;
            var text = new System.Text.StringBuilder();
            for (int i = 0; i < node.Array.Count; i++)
            {
                if (node.Array[i] == null || node.Array[i].Kind != JsonKind.String)
                    continue;
                if (text.Length > 0)
                    text.Append(',');
                text.Append(node.Array[i].String);
            }

            return text.ToString();
        }

        static string Text(JsonNode node, string key)
        {
            JsonNode child = node == null ? null : node.Get(key);
            return child != null && child.Kind == JsonKind.String ? child.String ?? string.Empty : string.Empty;
        }

        static double Num(JsonNode node, string key)
        {
            JsonNode child = node == null ? null : node.Get(key);
            return child != null && child.Kind == JsonKind.Number ? child.Number : 0d;
        }

        static bool Bool(JsonNode node, string key)
        {
            JsonNode child = node == null ? null : node.Get(key);
            return child != null && child.Kind == JsonKind.Bool && child.Bool;
        }

        sealed class RoutePlan
        {
            public string Id;
            public int RequiredStars;
            public int Gold;
            public int Spawns;
            public int Summons;
            public readonly List<WaveDefinition> Waves = new List<WaveDefinition>();
            public readonly List<bool> Star = new List<bool>();
            public readonly List<bool> Checkpoint = new List<bool>();
            public readonly List<string> Debut = new List<string>();
        }
    }
}
