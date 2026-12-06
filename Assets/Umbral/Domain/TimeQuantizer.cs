using System;

namespace Umbral.Domain
{
    /// <summary>
    /// Fixed 20 Hz simulation quantizer. Presentation may interpolate; rules advance in whole ticks.
    /// </summary>
    public static class TimeQuantizer
    {
        public const int TickHz = 20;

        public static int SecondsToTicks(double seconds)
        {
            if (seconds <= 0d || double.IsNaN(seconds) || double.IsInfinity(seconds))
                return 0;

            double scaled = seconds * TickHz;
            int ticks = (int)Math.Ceiling(scaled - 1e-9d);
            return ticks < 0 ? 0 : ticks;
        }
    }
}
