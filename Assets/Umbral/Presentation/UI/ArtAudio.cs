using UnityEngine;

namespace Umbral.Presentation.UI
{
    /// <summary>
    /// Menu music and the click cue. Volumes come from the existing settings.
    /// </summary>
    public static class ArtAudio
    {
        static AudioSource _music;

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
            if (UnityEngine.Application.isBatchMode || ArtSkin.Catalog == null)
                return;
            AudioClip clip = ArtSkin.Catalog.FindAudio("ambient_fortress");
            if (clip == null)
                return;
            AudioSource source = MusicSource();
            source.volume = UiMetrics.Music;
            if (source.clip == clip && source.isPlaying)
                return;
            source.clip = clip;
            source.loop = true;
            source.Play();
        }

        public static void ApplyMusicVolume()
        {
            if (_music != null)
                _music.volume = UiMetrics.Music;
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
