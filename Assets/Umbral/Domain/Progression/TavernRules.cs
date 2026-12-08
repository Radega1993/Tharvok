namespace Umbral.Domain.Progression
{
    public struct HeroRoll
    {
        public string RaceId;
        public int PhysicalBase;
        public int PhysicalGrowth;
        public int MagicBase;
        public int MagicGrowth;
    }

    public struct ItemOffer
    {
        public string Id;
        public int Cost;
        public int Physical;
        public int Magic;
    }

    /// <summary>
    /// Recruitment prices, racial power ranges and the level-36 class choice.
    /// The roll is seeded. It does not use the battle clock.
    /// </summary>
    public static class TavernRules
    {
        public const int FirstCharacterCost = 10;
        public const int StartingPurse = 10;
        public const int VictoryPurse = 0;
        public const int ClassLevel = 36;
        public const int SpecializationLevel = 67;

        public static readonly string[] Races =
        {
            "dwarf", "elf", "groshak", "korax", "lincer", "goblin", "draxxis", "human", "orc", "gnoll"
        };

        public static readonly string[] Classes =
        {
            "assassin", "berserker", "warlock", "knight", "sentinel", "shaman",
            "cleric", "druid", "mage", "paladin", "templar", "necromancer"
        };

        public static readonly ItemOffer[] Items =
        {
            new ItemOffer { Id = "blade", Cost = 8, Physical = 4, Magic = 0 },
            new ItemOffer { Id = "focus", Cost = 8, Physical = 0, Magic = 4 },
            new ItemOffer { Id = "charm", Cost = 12, Physical = 2, Magic = 2 }
        };

        public static int CharacterCost(int alreadyRecruited)
        {
            if (alreadyRecruited < 0)
                alreadyRecruited = 0;
            return Umbral.Domain.Content.V1Math.RecruitCost(alreadyRecruited);
        }

        public static bool IsRace(string raceId)
        {
            return IndexOf(Races, raceId) >= 0;
        }

        public static bool IsClass(string classId)
        {
            return IndexOf(Classes, classId) >= 0;
        }

        public static bool CanChooseClass(int level, string currentClass)
        {
            return level >= ClassLevel && string.IsNullOrEmpty(currentClass);
        }

        public static void Pace(string raceId, out double cooldown, out double range)
        {
            switch (raceId)
            {
                case "dwarf": cooldown = 1.25d; range = 2.6d; return;
                case "elf": cooldown = 1.00d; range = 3.4d; return;
                case "groshak": cooldown = 1.45d; range = 2.7d; return;
                case "korax": cooldown = 0.95d; range = 3.5d; return;
                case "lincer": cooldown = 0.90d; range = 3.1d; return;
                case "goblin": cooldown = 1.15d; range = 3.0d; return;
                case "draxxis": cooldown = 1.30d; range = 3.2d; return;
                case "orc": cooldown = 1.20d; range = 2.5d; return;
                case "gnoll": cooldown = 0.85d; range = 2.8d; return;
                default: cooldown = 1.10d; range = 3.0d; return;
            }
        }

        public static int Power(int baseValue, int growth, int level)
        {
            int step = level < 1 ? 0 : level - 1;
            int grown = growth < 0 ? 0 : growth;
            int start = baseValue < 0 ? 0 : baseValue;
            return start + step * grown;
        }

        public static HeroRoll RollHero(ref uint state)
        {
            int race = Roll(ref state, 0, Races.Length - 1);
            return RollForRace(ref state, Races[race]);
        }

        public static HeroRoll RollForRace(ref uint state, string raceId)
        {
            RaceBand band = Band(raceId);
            return new HeroRoll
            {
                RaceId = band.Id,
                PhysicalBase = Roll(ref state, band.PhysicalMin, band.PhysicalMax),
                PhysicalGrowth = Roll(ref state, band.PhysicalGrowMin, band.PhysicalGrowMax),
                MagicBase = Roll(ref state, band.MagicMin, band.MagicMax),
                MagicGrowth = Roll(ref state, band.MagicGrowMin, band.MagicGrowMax)
            };
        }

        public static ItemOffer FindItem(string id)
        {
            for (int i = 0; i < Items.Length; i++)
            {
                if (Items[i].Id == id)
                    return Items[i];
            }

            return default;
        }

        public static int Roll(ref uint state, int min, int max)
        {
            if (max < min)
            {
                int swap = min;
                min = max;
                max = swap;
            }

            uint span = (uint)(max - min + 1);
            return min + (int)(Next(ref state) % span);
        }

        public static uint Next(ref uint state)
        {
            if (state == 0)
                state = 1;
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            if (state == 0)
                state = 1;
            return state;
        }

        struct RaceBand
        {
            public string Id;
            public int PhysicalMin;
            public int PhysicalMax;
            public int PhysicalGrowMin;
            public int PhysicalGrowMax;
            public int MagicMin;
            public int MagicMax;
            public int MagicGrowMin;
            public int MagicGrowMax;
        }

        static RaceBand Band(string raceId)
        {
            switch (raceId)
            {
                case "dwarf": return new RaceBand { Id = "dwarf", PhysicalMin = 8, PhysicalMax = 14, PhysicalGrowMin = 2, PhysicalGrowMax = 3, MagicMin = 1, MagicMax = 5, MagicGrowMin = 0, MagicGrowMax = 1 };
                case "elf": return new RaceBand { Id = "elf", PhysicalMin = 5, PhysicalMax = 10, PhysicalGrowMin = 1, PhysicalGrowMax = 2, MagicMin = 6, MagicMax = 12, MagicGrowMin = 1, MagicGrowMax = 2 };
                case "groshak": return new RaceBand { Id = "groshak", PhysicalMin = 9, PhysicalMax = 15, PhysicalGrowMin = 2, PhysicalGrowMax = 3, MagicMin = 3, MagicMax = 8, MagicGrowMin = 1, MagicGrowMax = 2 };
                case "korax": return new RaceBand { Id = "korax", PhysicalMin = 6, PhysicalMax = 11, PhysicalGrowMin = 1, PhysicalGrowMax = 2, MagicMin = 4, MagicMax = 9, MagicGrowMin = 1, MagicGrowMax = 2 };
                case "lincer": return new RaceBand { Id = "lincer", PhysicalMin = 6, PhysicalMax = 11, PhysicalGrowMin = 1, PhysicalGrowMax = 2, MagicMin = 5, MagicMax = 10, MagicGrowMin = 1, MagicGrowMax = 2 };
                case "goblin": return new RaceBand { Id = "goblin", PhysicalMin = 3, PhysicalMax = 8, PhysicalGrowMin = 1, PhysicalGrowMax = 1, MagicMin = 7, MagicMax = 13, MagicGrowMin = 2, MagicGrowMax = 3 };
                case "draxxis": return new RaceBand { Id = "draxxis", PhysicalMin = 4, PhysicalMax = 9, PhysicalGrowMin = 1, PhysicalGrowMax = 2, MagicMin = 7, MagicMax = 13, MagicGrowMin = 2, MagicGrowMax = 3 };
                case "orc": return new RaceBand { Id = "orc", PhysicalMin = 10, PhysicalMax = 16, PhysicalGrowMin = 2, PhysicalGrowMax = 3, MagicMin = 1, MagicMax = 5, MagicGrowMin = 0, MagicGrowMax = 1 };
                case "gnoll": return new RaceBand { Id = "gnoll", PhysicalMin = 7, PhysicalMax = 13, PhysicalGrowMin = 1, PhysicalGrowMax = 2, MagicMin = 2, MagicMax = 7, MagicGrowMin = 1, MagicGrowMax = 1 };
                default: return new RaceBand { Id = "human", PhysicalMin = 5, PhysicalMax = 11, PhysicalGrowMin = 1, PhysicalGrowMax = 2, MagicMin = 5, MagicMax = 11, MagicGrowMin = 1, MagicGrowMax = 2 };
            }
        }

        public static double Aptitude(string raceId, bool physical, int baseValue, int growth)
        {
            RaceBand band = Band(raceId);
            double sum = 0d;
            int counted = 0;
            if (physical)
            {
                Fold(baseValue, band.PhysicalMin, band.PhysicalMax, ref sum, ref counted);
                Fold(growth, band.PhysicalGrowMin, band.PhysicalGrowMax, ref sum, ref counted);
            }
            else
            {
                Fold(baseValue, band.MagicMin, band.MagicMax, ref sum, ref counted);
                Fold(growth, band.MagicGrowMin, band.MagicGrowMax, ref sum, ref counted);
            }

            return counted == 0 ? 1d : sum / counted;
        }

        public static string Quality(string raceId, int physical, int physicalGrowth, int magic, int magicGrowth)
        {
            RaceBand band = Band(raceId);
            double sum = 0d;
            int counted = 0;
            Fold(physical, band.PhysicalMin, band.PhysicalMax, ref sum, ref counted);
            Fold(physicalGrowth, band.PhysicalGrowMin, band.PhysicalGrowMax, ref sum, ref counted);
            Fold(magic, band.MagicMin, band.MagicMax, ref sum, ref counted);
            Fold(magicGrowth, band.MagicGrowMin, band.MagicGrowMax, ref sum, ref counted);
            if (counted == 0)
                return "S+";
            double score = sum / counted;
            if (score >= 1d)
                return "S+";
            if (score >= 0.90d)
                return "S";
            if (score >= 0.75d)
                return "A";
            if (score >= 0.50d)
                return "B";
            if (score >= 0.25d)
                return "C";
            return "D";
        }

        static void Fold(int value, int min, int max, ref double sum, ref int counted)
        {
            if (max <= min)
                return;
            double span = (value - min) / (double)(max - min);
            if (span < 0d)
                span = 0d;
            if (span > 1d)
                span = 1d;
            sum += span;
            counted++;
        }

        static int IndexOf(string[] values, string id)
        {
            if (string.IsNullOrEmpty(id))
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
