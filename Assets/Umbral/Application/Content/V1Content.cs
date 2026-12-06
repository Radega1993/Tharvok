using System;
using System.Collections.Generic;
using Umbral.Application.Catalog;
using Umbral.Domain.Content;

namespace Umbral.Application.Content
{
    public sealed class RaceCard
    {
        public string Id;
        public string Name;
        public int PhysicalMin;
        public int PhysicalMax;
        public int PhysicalGrowMin;
        public int PhysicalGrowMax;
        public int MagicMin;
        public int MagicMax;
        public int MagicGrowMin;
        public int MagicGrowMax;
        public double Cooldown;
        public double Range;
        public string BodyFallback;
        public string PortraitFallback;
        public string BodyFile;
        public string PortraitFile;
    }

    public sealed class ClassCard
    {
        public string Id;
        public string Name;
        public string IconFile;
        public ClassNumbers Numbers;
    }

    public sealed class ItemCard
    {
        public string Id;
        public string Name;
        public string Slot;
        public string Subtype;
        public int Price;
        public int Physical;
        public int Magic;
        public double Range;
        public double CooldownReduction;
        public string IconFile;
    }

    /// <summary>
    /// V1 catalogs. Missing art files are allowed: each row names the file to drop in later.
    /// </summary>
    public static class V1Content
    {
        static readonly List<RaceCard> Races = new List<RaceCard>();
        static readonly List<ClassCard> Classes = new List<ClassCard>();
        static readonly List<ItemCard> Items = new List<ItemCard>();
        static readonly Dictionary<string, double> RouteGold = new Dictionary<string, double>();

        public static bool IsLoaded { get; private set; }
        public static int InitialGold { get; private set; } = 10;

        public static bool TryLoad(IContentSource source, out string error)
        {
            error = null;
            if (source == null)
            {
                error = "source";
                return false;
            }

            if (!source.TryRead("v1_races", out string races, out error))
                return false;
            if (!source.TryRead("v1_classes", out string classes, out error))
                return false;
            if (!source.TryRead("v1_items", out string items, out error))
                return false;
            if (!source.TryRead("v1_economy", out string economy, out error))
                return false;
            return TryParse(races, classes, items, economy, out error);
        }

        public static bool TryParse(string races, string classes, string items, string economy, out string error)
        {
            Races.Clear();
            Classes.Clear();
            Items.Clear();
            RouteGold.Clear();
            IsLoaded = false;
            try
            {
                ReadRaces(JsonParser.Parse(races));
                ReadClasses(JsonParser.Parse(classes));
                ReadItems(JsonParser.Parse(items));
                ReadEconomy(JsonParser.Parse(economy));
            }
            catch (FormatException ex)
            {
                error = ex.Message;
                return false;
            }

            if (Races.Count != 10 || CountRank(1) != 12 || CountRank(2) != 24 || Items.Count != 100)
            {
                error = "v1 counts";
                return false;
            }

            ItemCard first = FindItem("I001");
            ItemCard charm = FindItem("I003");
            if (first == null || first.Price != 8 || first.Physical != 4 || charm == null || charm.Slot != "accessory")
            {
                error = "v1 items";
                return false;
            }

            IsLoaded = true;
            error = null;
            return true;
        }

        public static RaceCard FindRace(string id)
        {
            for (int i = 0; i < Races.Count; i++)
            {
                if (Races[i].Id == id)
                    return Races[i];
            }

            return null;
        }

        public static ClassCard FindClass(string id)
        {
            for (int i = 0; i < Classes.Count; i++)
            {
                if (Classes[i].Id == id)
                    return Classes[i];
            }

            return null;
        }

        public static ItemCard FindItem(string id)
        {
            id = Alias(id);
            for (int i = 0; i < Items.Count; i++)
            {
                if (Items[i].Id == id)
                    return Items[i];
            }

            return null;
        }

        public static void CopyRank(int rank, List<ClassCard> into)
        {
            into.Clear();
            for (int i = 0; i < Classes.Count; i++)
            {
                if (Classes[i].Numbers.Rank == rank)
                    into.Add(Classes[i]);
            }
        }

        public static void CopyBranches(string parentId, List<ClassCard> into)
        {
            into.Clear();
            for (int i = 0; i < Classes.Count; i++)
            {
                if (Classes[i].Numbers.Rank == 2 && Classes[i].Numbers.ParentId == parentId)
                    into.Add(Classes[i]);
            }
        }

        public static void CopySlot(string slot, List<ItemCard> into)
        {
            into.Clear();
            for (int i = 0; i < Items.Count; i++)
            {
                if (Items[i].Slot == slot)
                    into.Add(Items[i]);
            }
        }

        public static int WaveGold(int wave, string routeId)
        {
            double multiplier = 1d;
            if (!string.IsNullOrEmpty(routeId) && RouteGold.TryGetValue(routeId, out double found))
                multiplier = found;
            return V1Math.WaveGold(wave, multiplier);
        }

        public static string Alias(string id)
        {
            if (id == "blade")
                return "I001";
            if (id == "focus")
                return "I002";
            if (id == "charm")
                return "I003";
            return id;
        }

        static int CountRank(int rank)
        {
            int count = 0;
            for (int i = 0; i < Classes.Count; i++)
            {
                if (Classes[i].Numbers.Rank == rank)
                    count++;
            }

            return count;
        }

        static void ReadRaces(JsonNode root)
        {
            JsonNode list = root.Get("races");
            if (list == null || list.Array == null)
                throw new FormatException("races");
            for (int i = 0; i < list.Array.Count; i++)
            {
                JsonNode node = list.Array[i];
                Races.Add(new RaceCard
                {
                    Id = Text(node, "id"),
                    Name = Text(node, "name"),
                    PhysicalMin = Int(node, "physicalMin"),
                    PhysicalMax = Int(node, "physicalMax"),
                    PhysicalGrowMin = Int(node, "physicalGrowMin"),
                    PhysicalGrowMax = Int(node, "physicalGrowMax"),
                    MagicMin = Int(node, "magicMin"),
                    MagicMax = Int(node, "magicMax"),
                    MagicGrowMin = Int(node, "magicGrowMin"),
                    MagicGrowMax = Int(node, "magicGrowMax"),
                    Cooldown = Num(node, "cooldown"),
                    Range = Num(node, "range"),
                    BodyFallback = Text(node, "bodyFallback"),
                    PortraitFallback = Text(node, "portraitFallback"),
                    BodyFile = Text(node, "bodyFile"),
                    PortraitFile = Text(node, "portraitFile")
                });
            }
        }

        static void ReadClasses(JsonNode root)
        {
            JsonNode list = root.Get("classes");
            if (list == null || list.Array == null)
                throw new FormatException("classes");
            for (int i = 0; i < list.Array.Count; i++)
            {
                JsonNode node = list.Array[i];
                JsonNode ability = node.Get("ability");
                Classes.Add(new ClassCard
                {
                    Id = Text(node, "id"),
                    Name = Text(node, "name"),
                    IconFile = Text(node, "iconFile"),
                    Numbers = new ClassNumbers
                    {
                        Id = Text(node, "id"),
                        Rank = Int(node, "rank"),
                        ParentId = Text(node, "parentId"),
                        Attack = Text(node, "attack"),
                        DamageBonus = Num(node, "damageBonus"),
                        CooldownReduction = Num(node, "cooldownReduction"),
                        RangeBonus = Num(node, "rangeBonus"),
                        AuraDamage = Num(node, "auraDamage"),
                        AuraRangeBonus = Num(node, "auraRangeBonus"),
                        PrioritizeAir = Bool(node, "prioritizeAir"),
                        AirDamageBonus = Num(node, "airDamageBonus"),
                        Attacks = Bool(node, "attacks"),
                        Ability = ReadAbility(ability)
                    }
                });
            }
        }

        static AbilityNumbers ReadAbility(JsonNode node)
        {
            if (node == null)
                return new AbilityNumbers { Direct = 1d };
            return new AbilityNumbers
            {
                Every = Int(node, "every"),
                Direct = Num(node, "direct"),
                Splash = Num(node, "splash"),
                SplashCount = Int(node, "splashCount"),
                SplashRadius = Num(node, "splashRadius"),
                SplashIfAir = Bool(node, "splashIfAir"),
                Slow = Num(node, "slow"),
                SlowSeconds = Num(node, "slowSeconds"),
                SlowExtra = Int(node, "slowExtra"),
                SlowRadius = Num(node, "slowRadius"),
                RootSeconds = Num(node, "rootSeconds"),
                RootExtra = Int(node, "rootExtra"),
                RootRadius = Num(node, "rootRadius"),
                Vulnerable = Num(node, "vulnerable"),
                VulnerableSeconds = Num(node, "vulnerableSeconds"),
                VulnerableExtra = Int(node, "vulnerableExtra"),
                VulnerableRadius = Num(node, "vulnerableRadius"),
                Dot = Num(node, "dot"),
                DotSeconds = Num(node, "dotSeconds"),
                DotExtra = Int(node, "dotExtra"),
                DotRadius = Num(node, "dotRadius"),
                Shred = Num(node, "shred"),
                ShredKind = Text(node, "shredKind"),
                ShredSeconds = Num(node, "shredSeconds"),
                ShredExtra = Int(node, "shredExtra"),
                ShredRadius = Num(node, "shredRadius"),
                MagicFromStat = Num(node, "magicFromStat"),
                MagicExtra = Int(node, "magicExtra"),
                MagicRadius = Num(node, "magicRadius"),
                ExecuteBelow = Num(node, "executeBelow"),
                Crit = Num(node, "crit"),
                OnKill = Num(node, "onKill"),
                OnKillCount = Int(node, "onKillCount"),
                OnKillRadius = Num(node, "onKillRadius"),
                FollowUpAttacks = Int(node, "followUpAttacks"),
                FollowUpDamage = Num(node, "followUpDamage"),
                PulseSeconds = Num(node, "pulseSeconds"),
                PulseHaste = Num(node, "pulseHaste"),
                PulseSlow = Num(node, "pulseSlow"),
                PulseSlowCount = Int(node, "pulseSlowCount")
            };
        }

        static void ReadItems(JsonNode root)
        {
            JsonNode list = root.Get("items");
            if (list == null || list.Array == null)
                throw new FormatException("items");
            for (int i = 0; i < list.Array.Count; i++)
            {
                JsonNode node = list.Array[i];
                Items.Add(new ItemCard
                {
                    Id = Text(node, "id"),
                    Name = Text(node, "name"),
                    Slot = Text(node, "slot"),
                    Subtype = Text(node, "subtype"),
                    Price = Int(node, "price"),
                    Physical = Int(node, "physical"),
                    Magic = Int(node, "magic"),
                    Range = Num(node, "range"),
                    CooldownReduction = Num(node, "cooldownReduction"),
                    IconFile = Text(node, "iconFile")
                });
            }
        }

        static void ReadEconomy(JsonNode root)
        {
            JsonNode economy = root.Get("economy");
            if (economy == null)
                throw new FormatException("economy");
            InitialGold = Int(economy, "initialGold");
            JsonNode routes = economy.Get("routeGold");
            if (routes == null || routes.Object == null)
                return;
            foreach (KeyValuePair<string, JsonNode> pair in routes.Object)
            {
                if (pair.Value != null && pair.Value.Kind == JsonKind.Number)
                    RouteGold[pair.Key] = pair.Value.Number;
            }
        }

        static string Text(JsonNode node, string key)
        {
            JsonNode child = node == null ? null : node.Get(key);
            if (child == null || child.Kind != JsonKind.String)
                return string.Empty;
            return child.String ?? string.Empty;
        }

        static int Int(JsonNode node, string key)
        {
            return (int)Num(node, key);
        }

        static double Num(JsonNode node, string key)
        {
            JsonNode child = node == null ? null : node.Get(key);
            if (child == null || child.Kind != JsonKind.Number)
                return 0d;
            return child.Number;
        }

        static bool Bool(JsonNode node, string key)
        {
            JsonNode child = node == null ? null : node.Get(key);
            return child != null && child.Kind == JsonKind.Bool && child.Bool;
        }
    }
}
