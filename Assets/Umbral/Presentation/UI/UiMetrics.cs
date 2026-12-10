using Umbral.Application.Progression;
using UnityEngine;

namespace Umbral.Presentation.UI
{
    /// <summary>
    /// Live copy of the accessibility settings the panels and the battle read.
    /// </summary>
    public static class UiMetrics
    {
        public static float TextScale { get; private set; } = 1f;
        public static float Music { get; private set; } = 1f;
        public static float Sfx { get; private set; } = 1f;
        public static bool ReduceVfx { get; private set; }
        public static bool Vibration { get; private set; }

        public static float ButtonHeight => 112f * Mathf.Max(1f, TextScale);

        public static void Apply(ProfileSettings settings)
        {
            if (settings == null)
                return;
            TextScale = (float)SettingsRules.ClampTextScale(settings.TextScale);
            Music = (float)SettingsRules.ClampVolume(settings.Music);
            Sfx = (float)SettingsRules.ClampVolume(settings.Sfx);
            ReduceVfx = settings.ReduceVfx;
            Vibration = settings.Vibration;
            float master = (float)SettingsRules.ClampVolume(settings.Master);
            // Exact zero mutes the Linux stream and the desktop remembers it after the game turns the volume back up.
            AudioListener.volume = master <= 0.001f ? 0.001f : master;
            ArtAudio.ApplyMusicVolume();
            ApplyQuality(SettingsRules.ClampQuality(settings.Quality));
        }

        static void ApplyQuality(int quality)
        {
            string[] names = QualitySettings.names;
            if (names == null || names.Length == 0)
                return;
            int level = quality <= 0 ? 0 : quality >= 2 ? names.Length - 1 : names.Length / 2;
            QualitySettings.SetQualityLevel(Mathf.Clamp(level, 0, names.Length - 1), true);
        }
    }
}
