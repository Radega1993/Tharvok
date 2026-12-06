using System;

namespace Umbral.Domain.Combat
{
    public static class BattleMath
    {
        public static double RoundMilli(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
                return 0d;
            return Math.Round(value, 3, MidpointRounding.AwayFromZero);
        }

        public static long Milli(double value)
        {
            return (long)Math.Round(RoundMilli(value) * 1000d, MidpointRounding.AwayFromZero);
        }

        public static int Whole(double value, string label)
        {
            double rounded = Math.Round(value, MidpointRounding.AwayFromZero);
            if (double.IsNaN(value) || double.IsInfinity(value) || Math.Abs(value - rounded) > 1e-6)
                throw new InvalidOperationException(label + " must be a whole number.");
            return (int)rounded;
        }
    }
}
