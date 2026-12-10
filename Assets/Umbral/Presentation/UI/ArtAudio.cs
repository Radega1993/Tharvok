using System.Globalization;
using TMPro;
using Umbral.Application.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace Umbral.Presentation.UI
{
    /// <summary>
    /// Looped route music and the click cue. Volumes come from the saved settings.
    /// </summary>
    public static class ArtAudio
    {
        public const string MenuTrack = "music_menu";

        static AudioSource _music;
        static SoundChip _chip;

        public static void Click()
        {
            if (ArtSkin.Catalog == null)
                return;
            AudioClip clip = ArtSkin.Catalog.FindAudio("click");
            if (clip == null)
                return;
            AudioSource source = MusicSource();
            source.PlayOneShot(clip, UiMetrics.Sfx);
        }

        public static void StartMusic()
        {
            Play(MenuTrack);
        }

        public static void PlayRoute(string routeId)
        {
            string id = routeId == "forest" ? "music_forest" : routeId == "ridge" ? "music_ridge" : "music_pass";
            Play(id);
        }

        public static void Play(string id)
        {
            EnsureChip();
            if (UnityEngine.Application.isBatchMode || ArtSkin.Catalog == null || string.IsNullOrEmpty(id))
                return;
            AudioClip clip = ArtSkin.Catalog.FindAudio(id);
            if (clip == null)
                return;
            if (clip.loadState == AudioDataLoadState.Unloaded)
                clip.LoadAudioData();
            AudioSource source = MusicSource();
            source.volume = UiMetrics.Music;
            source.loop = true;
            source.priority = 0;
            source.spatialBlend = 0f;
            if (source.clip == clip && source.isPlaying)
                return;
            source.clip = clip;
            source.Play();
        }

        public static void Cue(string id)
        {
            if (ArtSkin.Catalog == null || string.IsNullOrEmpty(id))
                return;
            AudioClip clip = ArtSkin.Catalog.FindAudio(id);
            if (clip == null)
                return;
            MusicSource().PlayOneShot(clip, UiMetrics.Sfx);
        }

        public static void ApplyMusicVolume()
        {
            if (_music != null)
                _music.volume = UiMetrics.Music;
        }

        public static void CycleVolume()
        {
            Click();
            ProfileState profile = ProfileService.Profile;
            if (profile == null || profile.Settings == null)
                return;
            profile.Settings.Master = SettingsRules.NextVolume(profile.Settings.Master);
            ProfileService.Save();
        }

        static void EnsureChip()
        {
            if (UnityEngine.Application.isBatchMode || _chip != null)
                return;
            var root = new GameObject("SoundChipCanvas");
            Object.DontDestroyOnLoad(root);
            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();

            var go = new GameObject("SoundLevel", typeof(RectTransform));
            go.transform.SetParent(root.transform, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.pivot = Vector2.zero;
            rect.sizeDelta = new Vector2(168f, 64f);
            rect.anchoredPosition = new Vector2(18f, 14f);
            var image = go.AddComponent<Image>();
            image.color = new Color(0.07f, 0.08f, 0.06f, 0.72f);
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.72f, 0.58f, 0.28f, 0.85f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1f, 0.95f, 0.8f, 1f);
            colors.pressedColor = new Color(0.75f, 0.65f, 0.4f, 1f);
            button.colors = colors;
            button.onClick.AddListener(CycleVolume);

            var textGo = new GameObject("Label", typeof(RectTransform));
            textGo.transform.SetParent(go.transform, false);
            RectTransform textRect = textGo.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(8f, 4f);
            textRect.offsetMax = new Vector2(-8f, -4f);
            var label = textGo.AddComponent<TextMeshProUGUI>();
            label.font = UiFactory.FindFont();
            label.fontSize = 22f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(0.93f, 0.9f, 0.82f, 1f);
            label.raycastTarget = false;
            label.text = string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.sound.level"), "100");
            _chip = go.AddComponent<SoundChip>();
            _chip.Bind(label);
        }

        static AudioSource MusicSource()
        {
            if (_music != null)
                return _music;
            var go = new GameObject("ArtMusic");
            Object.DontDestroyOnLoad(go);
            _music = go.AddComponent<AudioSource>();
            _music.playOnAwake = false;
            _music.loop = true;
            _music.spatialBlend = 0f;
            return _music;
        }
    }
}
