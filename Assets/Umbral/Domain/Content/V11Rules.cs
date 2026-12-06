using System;

namespace Umbral.Domain.Content
{
    public enum ItemOrigin
    {
        Starter,
        Stars5,
        Stars10,
        Stars15,
        Boss,
        Challenge,
        Secret
    }

    public enum AttackFocus
    {
        Front,
        Back,
        MostHp,
        LeastHp,
        Fastest,
        Armored,
        Air,
        Elite,
        Support,
        Revealed
    }

    public enum PedestalKind
    {
        Plain,
        Rise,
        Forest,
        RuneRuin,
        Bulwark,
        Forge
    }

    public struct TargetOption
    {
        public int SpawnId;
        public double Progress;
        public double Hp;
        public double Speed;
        public bool Armored;
        public bool Air;
        public bool Elite;
        public bool Support;
        public bool Revealed;
    }

    public struct WavePay
    {
        public int Budget;
        public int LootPool;
        public int VictoryBonus;
        public int BossMargin;
        public int Paid;
    }

    /// <summary>
    /// V1.1 contracts that do not depend on the live scene: prices, payout, passives, targeting, terrain, items and meta.
    /// </summary>
    public static class V11Rules
    {
        public const int ContentVersion = 11;
        public const int DirectedStars = 3;
        public const int MaxPresets = 8;
        public const int MaxCompany = 6;
        public const int EndlessCap = 1000;

        public static int SpeedCap(int stars)
        {
            if (stars >= 10)
                return 4;
            if (stars >= 5)
                return 3;
            return 2;
        }

        public static bool CanExpedition(int wave, int highestCleared)
        {
            return wave >= 1 && wave <= 100 && wave <= highestCleared;
        }

        public static bool CanPickAnyWave(bool routeBossDefeated, int wave)
        {
            return routeBossDefeated && wave >= 1 && wave <= 100;
        }

        public static int PrepSeconds(int requested)
        {
            if (requested < 1)
                return 1;
            if (requested > 5)
                return 5;
            return requested;
        }

        public static WavePay PayWave(int wave, double routeMultiplier, bool victory, bool abandoned, int[] weights, int[] spawnIds, bool[] defeated)
        {
            var pay = new WavePay();
            if (abandoned || wave < 1)
                return pay;
            int budget = Budget(wave, routeMultiplier, false);
            pay.Budget = budget;
            pay.LootPool = (int)Math.Floor(0.6d * budget);
            pay.VictoryBonus = budget - pay.LootPool;
            pay.BossMargin = wave == 100 ? Budget(wave, routeMultiplier, true) - budget : 0;
            int[] shares = SplitLoot(pay.LootPool, weights, spawnIds);
            int loot = 0;
            int count = shares == null ? 0 : shares.Length;
            for (int i = 0; i < count; i++)
            {
                if (defeated != null && i < defeated.Length && defeated[i])
                    loot += shares[i];
            }

            pay.Paid = loot;
            if (victory)
                pay.Paid += pay.VictoryBonus + pay.BossMargin;
            return pay;
        }

        public static int EconomyBonus(int baseLoot, int requested)
        {
            if (baseLoot <= 0 || requested <= 0)
                return 0;
            int cap = (int)Math.Floor(0.25d * baseLoot);
            return requested > cap ? cap : requested;
        }

        public static int Budget(int wave, double routeMultiplier, bool includeBossBonus)
        {
            if (wave < 1)
                return 0;
            if (routeMultiplier < 0d)
                routeMultiplier = 0d;
            int count = V1Math.ScheduledEnemies(wave);
            int milestone = wave % 10 == 0 ? 8 : 0;
            int raw = 6 + (wave - 1) / 3 + count / 4 + milestone;
            if (includeBossBonus && wave == 100)
                raw += 75;
            return (int)Math.Floor(raw * routeMultiplier);
        }

        public static int[] SplitLoot(int pool, int[] weights, int[] spawnIds)
        {
            int count = weights == null ? 0 : weights.Length;
            var shares = new int[count];
            if (pool <= 0 || count == 0)
                return shares;
            var local = new int[count];
            int total = 0;
            for (int i = 0; i < count; i++)
            {
                local[i] = weights[i] < 0 ? 0 : weights[i];
                total += local[i];
            }

            if (total <= 0)
                return shares;
            var fraction = new int[count];
            int given = 0;
            for (int i = 0; i < count; i++)
            {
                shares[i] = (int)((long)pool * local[i] / total);
                fraction[i] = (int)((long)pool * local[i] % total);
                given += shares[i];
            }

            int left = pool - given;
            var order = new int[count];
            for (int i = 0; i < count; i++)
                order[i] = i;
            for (int i = 0; i < count; i++)
            {
                for (int j = i + 1; j < count; j++)
                {
                    int spawnA = spawnIds != null && order[i] < spawnIds.Length ? spawnIds[order[i]] : order[i];
                    int spawnB = spawnIds != null && order[j] < spawnIds.Length ? spawnIds[order[j]] : order[j];
                    bool swap = fraction[order[j]] > fraction[order[i]]
                        || (fraction[order[j]] == fraction[order[i]] && spawnB < spawnA);
                    if (swap)
                    {
                        int tmp = order[i];
                        order[i] = order[j];
                        order[j] = tmp;
                    }
                }
            }

            for (int i = 0; i < left; i++)
                shares[order[i % count]]++;
            return shares;
        }

        public static double RacialDirect(string raceId, int level, string situation)
        {
            int tier = level >= 20 ? 2 : level >= 10 ? 1 : 0;
            if (raceId == "dwarf" && situation == "armored")
                return tier == 2 ? 0.12d : tier == 1 ? 0.10d : 0.08d;
            if (raceId == "elf" && situation == "far")
                return tier == 2 ? 0.10d : tier == 1 ? 0.08d : 0.06d;
            if (raceId == "lincer" && situation == "slowed")
                return tier == 2 ? 0.15d : tier == 1 ? 0.12d : 0.08d;
            if (raceId == "human" && (situation == "physical" || situation == "magic"))
                return tier == 2 ? 0.06d : tier == 1 ? 0.05d : 0.04d;
            if (raceId == "orc" && situation == "execute")
                return tier == 2 ? 0.15d : tier == 1 ? 0.12d : 0.08d;
            if (raceId == "gnoll" && situation == "pack")
                return tier == 2 ? 0.08d : tier == 1 ? 0.06d : 0.04d;
            return 0d;
        }

        public static int GnollPackAllies(int neighbors)
        {
            if (neighbors < 0)
                return 0;
            return neighbors > 2 ? 2 : neighbors;
        }

        public static int GoblinGoldCap(int level)
        {
            if (level >= 20)
                return 4;
            if (level >= 10)
                return 3;
            return 2;
        }

        public static double GroshakSplash(int level)
        {
            if (level >= 20)
                return 0.35d;
            if (level >= 10)
                return 0.30d;
            return 0.25d;
        }

        public static double DraxxisBurn(int level)
        {
            if (level >= 20)
                return 0.25d;
            if (level >= 10)
                return 0.20d;
            return 0.15d;
        }

        public static bool RevealsHidden(string raceId)
        {
            return raceId == "korax";
        }

        public static double MasteryDirect(int level, bool attacks)
        {
            if (!attacks)
                return 0d;
            if (level >= 100)
                return 0.08d;
            if (level >= 85)
                return 0.05d;
            if (level >= 50)
                return 0.03d;
            return 0d;
        }

        public static double ClericAuraRadius(int level, double baseRadius)
        {
            double bonus = 0d;
            if (level >= 100)
                bonus = 0.3d;
            else if (level >= 85)
                bonus = 0.2d;
            else if (level >= 50)
                bonus = 0.1d;
            double radius = baseRadius + bonus;
            if (radius > 6d)
                return 6d;
            if (radius < 0d)
                return 0d;
            return radius;
        }

        public static int PickTarget(AttackFocus focus, TargetOption[] options)
        {
            if (options == null || options.Length == 0)
                return -1;
            int chosen = -1;
            for (int i = 0; i < options.Length; i++)
            {
                if (!Matches(focus, options[i]))
                    continue;
                if (chosen < 0 || Better(options[i], options[chosen], focus))
                    chosen = i;
            }

            if (chosen >= 0 || focus == AttackFocus.Front)
                return chosen;
            return PickTarget(AttackFocus.Front, options);
        }

        public static PedestalKind TerrainAt(string routeId, int slotIndex)
        {
            PedestalKind[] row = routeId == "forest" ? Forest : routeId == "ridge" ? Ridge : Pass;
            if (slotIndex < 0 || slotIndex >= row.Length)
                return PedestalKind.Plain;
            return row[slotIndex];
        }

        public static double TerrainRange(PedestalKind kind, bool forestAffinity)
        {
            if (kind == PedestalKind.Rise)
                return 0.5d;
            if (kind == PedestalKind.Forest && forestAffinity)
                return 0.3d;
            return 0d;
        }

        public static double TerrainPhysical(PedestalKind kind)
        {
            return kind == PedestalKind.Bulwark ? 0.10d : 0d;
        }

        public static double TerrainMagic(PedestalKind kind)
        {
            return kind == PedestalKind.RuneRuin ? 0.10d : 0d;
        }

        public static double TerrainBurn(PedestalKind kind)
        {
            return kind == PedestalKind.Forge ? 0.15d : 0d;
        }

        public static bool ForestAffinity(string classId)
        {
            return classId == "druid" || classId == "sentinel"
                || (classId != null && (classId.StartsWith("druid_") || classId.StartsWith("sentinel_")));
        }

        public static ItemOrigin OriginOf(string itemId)
        {
            string id = Canonical(itemId);
            if (Contains(Starters, id))
                return ItemOrigin.Starter;
            if (Contains(Bosses, id))
                return ItemOrigin.Boss;
            if (Contains(Challenges, id))
                return ItemOrigin.Challenge;
            if (Contains(Secrets, id))
                return ItemOrigin.Secret;
            int index = IndexOf(StarItems(), id);
            if (index < 0)
                return ItemOrigin.Starter;
            if (index < 10)
                return ItemOrigin.Stars5;
            if (index < 20)
                return ItemOrigin.Stars10;
            return ItemOrigin.Stars15;
        }

        public static bool CanBuy(string itemId, int stars, string[] ownedModels, string[] grantedModels)
        {
            string id = Canonical(itemId);
            if (string.IsNullOrEmpty(id) || id.Length != 4 || id[0] != 'I')
                return true;
            if (!int.TryParse(id.Substring(1), out int number) || number < 1 || number > 100)
                return false;
            if (Contains(ownedModels, id) || Contains(grantedModels, id))
                return true;
            ItemOrigin origin = OriginOf(id);
            if (origin == ItemOrigin.Starter)
                return true;
            if (origin == ItemOrigin.Stars5)
                return stars >= 5;
            if (origin == ItemOrigin.Stars10)
                return stars >= 10;
            if (origin == ItemOrigin.Stars15)
                return stars >= 15;
            return false;
        }

        public static string[] StarItems()
        {
            var rest = new string[30];
            int cursor = 0;
            for (int n = 1; n <= 100; n++)
            {
                string id = "I" + n.ToString("000");
                if (Contains(Starters, id) || Contains(Bosses, id) || Contains(Challenges, id) || Contains(Secrets, id))
                    continue;
                rest[cursor++] = id;
            }

            return rest;
        }

        public static int CatalogCount(string kind)
        {
            if (kind == "race")
                return 10;
            if (kind == "class")
                return 12;
            if (kind == "branch")
                return 24;
            if (kind == "item")
                return 100;
            if (kind == "enemy")
                return 18;
            if (kind == "boss")
                return 3;
            return 0;
        }

        public static bool KnownEnemy(string id)
        {
            return Contains(Enemies, id);
        }

        public static int EnemyIntroWave(string routeId, string enemyId)
        {
            if (routeId == "pass")
            {
                if (enemyId == "stone_guard" || enemyId == "rune_bearer")
                    return 11;
                if (enemyId == "rage" || enemyId == "banner")
                    return 26;
                if (enemyId == "stalker")
                    return 51;
                if (enemyId == "abyssal")
                    return 76;
            }
            else if (routeId == "forest")
            {
                if (enemyId == "regenerating" || enemyId == "brood")
                    return 11;
                if (enemyId == "healer" || enemyId == "mist_beast")
                    return 26;
                if (enemyId == "purifier")
                    return 51;
                if (enemyId == "stalker" || enemyId == "banner")
                    return 76;
            }
            else if (routeId == "ridge")
            {
                if (enemyId == "ash_shell" || enemyId == "stone_guard")
                    return 11;
                if (enemyId == "rune_bearer" || enemyId == "harpy")
                    return 26;
                if (enemyId == "rage" || enemyId == "abyssal")
                    return 51;
                if (enemyId == "healer" || enemyId == "purifier" || enemyId == "banner")
                    return 76;
            }

            return 0;
        }

        public static string ChallengeItem(string challengeId, string routeId)
        {
            int route = routeId == "forest" ? 1 : routeId == "ridge" ? 2 : 0;
            if (challengeId == "small")
                return new[] { "I011", "I032", "I052" }[route];
            if (challengeId == "bare")
                return new[] { "I019", "I038", "I072" }[route];
            if (challengeId == "steel")
                return new[] { "I021", "I040", "I080" }[route];
            if (challengeId == "rune")
                return new[] { "I029", "I041", "I090" }[route];
            if (challengeId == "perfect")
                return new[] { "I031", "I042", "I098" }[route];
            return string.Empty;
        }

        public static int ContractGold(string contractId)
        {
            if (contractId == "six_recruits")
                return 30;
            if (contractId == "first_item")
                return 10;
            if (contractId == "first_class")
                return 50;
            if (contractId == "first_spec")
                return 100;
            if (contractId == "six_hundred")
                return 250;
            if (contractId == "clean_route")
                return 100;
            return 0;
        }

        public static string SecretItem(string discoveryId)
        {
            if (discoveryId == "legend")
                return "I088";
            if (discoveryId == "ten_races")
                return "I089";
            if (discoveryId == "eighteen")
                return "I091";
            if (discoveryId == "three_bosses")
                return "I099";
            if (discoveryId == "fifteen_challenges")
                return "I100";
            return string.Empty;
        }

        public static double EndlessHp(int wave)
        {
            if (wave <= 100)
                return 1d;
            int step = wave > EndlessCap ? EndlessCap - 100 : wave - 100;
            return Math.Pow(1.035d, step);
        }

        public static double EndlessGold(int wave)
        {
            if (wave <= 100)
                return 1d;
            int step = wave > EndlessCap ? EndlessCap - 100 : wave - 100;
            double bonus = 0.005d * step;
            if (bonus > 0.5d)
                bonus = 0.5d;
            return 1d + bonus;
        }

        public static int EndlessExtra(int wave)
        {
            if (wave <= 100)
                return 0;
            int step = wave > EndlessCap ? EndlessCap - 100 : wave - 100;
            return step / 5;
        }

        public static bool UniqueStatsFit()
        {
            return Fits("dwarf", 14, 2, 3, 1) && Fits("elf", 7, 2, 12, 2) && Fits("draxxis", 8, 1, 13, 3);
        }

        public static readonly string[] Starters =
        {
            "I001", "I002", "I003", "I004", "I005", "I006", "I007", "I008",
            "I013", "I014", "I015", "I016",
            "I023", "I024", "I025", "I026", "I027",
            "I033", "I034", "I035",
            "I043", "I044", "I045", "I046", "I047",
            "I053", "I054", "I055", "I056",
            "I063", "I064", "I065",
            "I083", "I084", "I085"
        };

        public static readonly string[] Bosses =
        {
            "I009", "I010", "I018", "I057", "I077",
            "I030", "I048", "I049", "I050", "I070",
            "I012", "I022", "I062", "I079", "I082"
        };

        public static readonly string[] Challenges =
        {
            "I011", "I019", "I021", "I029", "I031", "I032", "I038", "I040", "I041", "I042",
            "I052", "I072", "I080", "I090", "I098"
        };

        public static readonly string[] Secrets = { "I088", "I089", "I091", "I099", "I100" };

        public static readonly string[] EffectItems =
        {
            "I007", "I011", "I015", "I018", "I020", "I025", "I028", "I030", "I031", "I035",
            "I037", "I038", "I045", "I047", "I049", "I050", "I051", "I055", "I057", "I059",
            "I066", "I069", "I079", "I082", "I085", "I088", "I089", "I093", "I094", "I100"
        };

        public static readonly string[] Enemies =
        {
            "raider", "runner", "armored", "wraith", "harpy", "chieftain",
            "stalker", "regenerating", "rune_bearer", "brood", "purifier", "abyssal",
            "stone_guard", "rage", "ash_shell", "healer", "mist_beast", "banner"
        };

        static readonly PedestalKind[] Pass =
        {
            PedestalKind.Plain, PedestalKind.Plain, PedestalKind.Rise, PedestalKind.Bulwark,
            PedestalKind.Plain, PedestalKind.RuneRuin, PedestalKind.Plain, PedestalKind.Rise,
            PedestalKind.Bulwark, PedestalKind.Plain, PedestalKind.Rise, PedestalKind.RuneRuin,
            PedestalKind.Plain, PedestalKind.Bulwark, PedestalKind.Rise, PedestalKind.RuneRuin
        };

        static readonly PedestalKind[] Forest =
        {
            PedestalKind.Plain, PedestalKind.Forest, PedestalKind.Plain, PedestalKind.Forest,
            PedestalKind.Rise, PedestalKind.Plain, PedestalKind.RuneRuin, PedestalKind.Forest,
            PedestalKind.Plain, PedestalKind.Forest, PedestalKind.Rise, PedestalKind.Plain,
            PedestalKind.RuneRuin, PedestalKind.Forest, PedestalKind.Plain, PedestalKind.Rise
        };

        static readonly PedestalKind[] Ridge =
        {
            PedestalKind.Plain, PedestalKind.Bulwark, PedestalKind.Forge, PedestalKind.Plain,
            PedestalKind.Rise, PedestalKind.Bulwark, PedestalKind.Plain, PedestalKind.Forge,
            PedestalKind.Bulwark, PedestalKind.Plain, PedestalKind.Rise, PedestalKind.Forge,
            PedestalKind.Plain, PedestalKind.Bulwark, PedestalKind.Rise, PedestalKind.Plain
        };

        static bool Fits(string raceId, int physical, int physicalGrowth, int magic, int magicGrowth)
        {
            switch (raceId)
            {
                case "dwarf":
                    return In(physical, 8, 14) && In(physicalGrowth, 2, 3) && In(magic, 1, 5) && In(magicGrowth, 0, 1);
                case "elf":
                    return In(physical, 5, 10) && In(physicalGrowth, 1, 2) && In(magic, 6, 12) && In(magicGrowth, 1, 2);
                case "draxxis":
                    return In(physical, 4, 9) && In(physicalGrowth, 1, 2) && In(magic, 7, 13) && In(magicGrowth, 2, 3);
                default:
                    return false;
            }
        }

        static bool In(int value, int min, int max)
        {
            return value >= min && value <= max;
        }

        static bool Matches(AttackFocus focus, TargetOption option)
        {
            if (focus == AttackFocus.Armored)
                return option.Armored;
            if (focus == AttackFocus.Air)
                return option.Air;
            if (focus == AttackFocus.Elite)
                return option.Elite;
            if (focus == AttackFocus.Support)
                return option.Support;
            if (focus == AttackFocus.Revealed)
                return option.Revealed;
            return true;
        }

        static bool Better(TargetOption next, TargetOption current, AttackFocus focus)
        {
            int score = Compare(next, current, focus);
            if (score != 0)
                return score > 0;
            if (next.Progress != current.Progress)
                return next.Progress > current.Progress;
            if (next.Hp != current.Hp)
                return next.Hp < current.Hp;
            return next.SpawnId < current.SpawnId;
        }

        static int Compare(TargetOption next, TargetOption current, AttackFocus focus)
        {
            if (focus == AttackFocus.Back)
                return next.Progress < current.Progress ? 1 : next.Progress > current.Progress ? -1 : 0;
            if (focus == AttackFocus.MostHp)
                return next.Hp > current.Hp ? 1 : next.Hp < current.Hp ? -1 : 0;
            if (focus == AttackFocus.LeastHp)
                return next.Hp < current.Hp ? 1 : next.Hp > current.Hp ? -1 : 0;
            if (focus == AttackFocus.Fastest)
                return next.Speed > current.Speed ? 1 : next.Speed < current.Speed ? -1 : 0;
            return 0;
        }

        static string Canonical(string itemId)
        {
            if (itemId == "blade")
                return "I001";
            if (itemId == "focus")
                return "I002";
            if (itemId == "charm")
                return "I003";
            return itemId ?? string.Empty;
        }

        static bool Contains(string[] values, string id)
        {
            return IndexOf(values, id) >= 0;
        }

        static int IndexOf(string[] values, string id)
        {
            if (values == null || string.IsNullOrEmpty(id))
                return -1;
            for (int i = 0; i < values.Length; i++)
            {
                if (values[i] == id)
                    return i;
            }

            return -1;
        }
    }
}
