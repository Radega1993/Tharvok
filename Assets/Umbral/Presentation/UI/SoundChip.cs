using System.Globalization;
using TMPro;
using Umbral.Application.Progression;
using UnityEngine;

namespace Umbral.Presentation.UI
{
    /// <summary>
    /// Small always-on volume chip. A tap steps the master volume down to mute, then back to full.
    /// </summary>
    public sealed class SoundChip : MonoBehaviour
    {
        TMP_Text _label;
        int _shown = -2;
        string _locale = string.Empty;

        public void Bind(TMP_Text label)
        {
            _label = label;
            Refresh(true);
        }

        void LateUpdate()
        {
            Place();
            Refresh(false);
        }

        void Place()
        {
            var rect = (RectTransform)transform;
            Rect safe = Screen.safeArea;
            float x = Screen.width <= 0 ? 0f : safe.xMin / Screen.width;
            float y = Screen.height <= 0 ? 0f : safe.yMin / Screen.height;
            rect.anchorMin = new Vector2(x, y);
            rect.anchorMax = new Vector2(x, y);
        }

        void Refresh(bool force)
        {
            int level = Level();
            string locale = Loc.Locale ?? string.Empty;
            if (!force && level == _shown && locale == _locale)
                return;
            _shown = level;
            _locale = locale;
            if (_label == null)
                return;
            _label.text = level <= 0
                ? Loc.Get("ui.sound.mute")
                : string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.sound.level"), level.ToString(CultureInfo.InvariantCulture));
        }

        static int Level()
        {
            ProfileState profile = ProfileService.Profile;
            double master = profile != null && profile.Settings != null ? profile.Settings.Master : AudioListener.volume;
            return Mathf.RoundToInt((float)SettingsRules.ClampVolume(master) * 100f);
        }
    }
}
