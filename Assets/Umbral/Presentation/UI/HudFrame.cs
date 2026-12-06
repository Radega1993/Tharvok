using System;

namespace Umbral.Presentation.UI
{
    /// <summary>
    /// Reserves the top and bottom bands so the 20×12 field stays fully visible.
    /// </summary>
    public static class HudFrame
    {
        public const float TitleBand = 128f;
        public const float StatusBand = 148f;

        public static float ActionBand(float textScale)
        {
            return Math.Max(128f, 112f * FloorScale(textScale) + 8f);
        }

        public static float RosterBand(float textScale)
        {
            return Math.Max(136f, 112f * FloorScale(textScale) + 16f);
        }

        public static float MapHeight(float screenHeight, float textScale)
        {
            return screenHeight - TitleBand - ActionBand(textScale) - StatusBand - RosterBand(textScale);
        }

        public static bool MapFits(float screenWidth, float screenHeight, float textScale)
        {
            return screenWidth >= 640f && MapHeight(screenHeight, textScale) >= 160f;
        }

        static float FloorScale(float textScale)
        {
            if (float.IsNaN(textScale) || textScale < 1f)
                return 1f;
            if (textScale > 1.6f)
                return 1.6f;
            return textScale;
        }
    }
}
