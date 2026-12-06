using System;

namespace Umbral.Domain.Content
{
    /// <summary>
    /// V1 prices and wave pay. The catalogs supply the multipliers.
    /// Purchases 1–6 stay 10, 15, 23, 34, 51 and 76. From the 7th, min(500, 100 + 25 × (n − 7)).
    /// </summary>
    public static class V1Math
    {
        public const int LevelCap = 99;
        public const int ClassLevel = 36;
        public const int SpecializationLevel = 67;

        public static int RecruitCost(int alreadyPurchased)
        {
            if (alreadyPurchased < 0)
                alreadyPurchased = 0;
            int ordinal = alreadyPurchased + 1;
            if (ordinal <= 6)
                return EarlyRecruitCost(alreadyPurchased);
            int scaled = 100 + 25 * (ordinal - 7);
            return scaled > 500 ? 500 : scaled;
        }

        public static int DirectedRecruitCost(int normalCost)
        {
            if (normalCost < 0)
                normalCost = 0;
            return (normalCost * 3 + 1) / 2;
        }

        static int EarlyRecruitCost(int alreadyPurchased)
        {
            long numer = 10;
            long denom = 1;
            for (int i = 0; i < alreadyPurchased; i++)
            {
                if (numer > long.MaxValue / 3 || denom > long.MaxValue / 2)
                    return int.MaxValue;
                numer *= 3;
                denom *= 2;
            }

            long rounded = (numer + denom / 2) / denom;
            if (rounded > int.MaxValue)
                return int.MaxValue;
            return (int)rounded;
        }

        public static int TrainingCost(int level)
        {
            if (level < 1)
                level = 1;
            int step = level - 1;
            int curve = 2 + step / 8 + (step * step) / 500;
            return curve * 8;
        }

        public static int ScheduledEnemies(int wave)
        {
            if (wave >= 100)
                return 1;
            if (wave < 1)
                return 0;
            int count = 5 + (wave - 1) / 4;
            return count > 30 ? 30 : count;
        }

        public static int WaveGold(int wave, double routeMultiplier)
        {
            if (wave < 1)
                return 0;
            if (routeMultiplier < 0)
                routeMultiplier = 0;
            int count = ScheduledEnemies(wave);
            int milestone = wave % 10 == 0 ? 8 : 0;
            if (wave == 100)
                milestone += 75;
            int raw = 6 + (wave - 1) / 3 + count / 4 + milestone;
            return (int)Math.Floor(raw * routeMultiplier);
        }
    }
}
