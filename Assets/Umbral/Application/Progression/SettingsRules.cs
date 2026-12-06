namespace Umbral.Application.Progression
{
    /// <summary>
    /// Clamps the saved accessibility values. Presentation reads the result; the rules stay here.
    /// </summary>
    public static class SettingsRules
    {
        public const double MinTextScale = 0.8d;
        public const double MaxTextScale = 1.6d;

        public static double ClampTextScale(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
                return 1d;
            if (value < MinTextScale)
                return MinTextScale;
            if (value > MaxTextScale)
                return MaxTextScale;
            return value;
        }

        public static double ClampVolume(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
                return 1d;
            if (value < 0d)
                return 0d;
            if (value > 1d)
                return 1d;
            return value;
        }

        public static int ClampQuality(int value)
        {
            if (value < 0)
                return 0;
            if (value > 2)
                return 2;
            return value;
        }
    }
}
