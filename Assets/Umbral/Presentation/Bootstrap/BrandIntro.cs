using System;
using System.Collections;
using TMPro;
using Umbral.Presentation.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Umbral.Presentation.Bootstrap
{
    /// <summary>
    /// One-shot intro. The subtitle is already burned into the clip. This view does not add copy.
    /// </summary>
    public sealed class BrandIntro : MonoBehaviour
    {
        const float SkipAfter = 0.6f;
        const float PrepareLimit = 3f;
        const float FallbackHold = 1.5f;
        const float AbsoluteLimit = 11f;

        [SerializeField] VideoClip clip;
        [SerializeField] Sprite fallback;

        Action _onDone;
        bool _started;
        bool _done;
        bool _stillOnly;
        bool _failed;
        bool _ended;
        bool _playing;
        bool _pausedNow;
        float _t0;
        float _pauseStart;
        float _paused;
        VideoPlayer _player;
        AudioSource _audio;
        RenderTexture _target;
        GameObject _canvas;
        GameObject _videoObject;
        GameObject _stillObject;
        GameObject _skipObject;
        GameObject _ownedEvents;

        public void Configure(VideoClip video, Sprite still, bool stillOnly = false)
        {
            if (_started)
                return;
            clip = video;
            fallback = still;
            _stillOnly = stillOnly;
        }

        public void Begin(Action onDone)
        {
            if (_done)
                return;
            _onDone = onDone;
            if (_started)
                return;
            _started = true;
            _t0 = Time.realtimeSinceStartup;
            ProfileService.ApplySavedAudio();
            StartCoroutine(Run());
        }

        public void Skip()
        {
            if (!_started || Clock() < SkipAfter)
                return;
            Finish();
        }

        void Update()
        {
            if (!_started || _done)
                return;
            if (Clock() >= AbsoluteLimit)
            {
                Finish();
                return;
            }

            if (_skipObject != null && !_skipObject.activeSelf && Clock() >= SkipAfter)
                _skipObject.SetActive(true);
            if (Clock() < SkipAfter)
                return;
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.escapeKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
                Finish();
        }

        void OnApplicationPause(bool paused)
        {
            if (_done)
                return;
            if (paused)
            {
                _pauseStart = Time.realtimeSinceStartup;
                _pausedNow = true;
                if (_playing && _player != null)
                    _player.Pause();
                if (_audio != null)
                    _audio.Pause();
                return;
            }

            if (_pauseStart > 0f)
                _paused += Time.realtimeSinceStartup - _pauseStart;
            _pauseStart = 0f;
            _pausedNow = false;
            if (_playing && _player != null)
                _player.Play();
            if (_playing && _audio != null)
                _audio.UnPause();
        }

        IEnumerator Run()
        {
            yield return null;
            if (_done)
                yield break;
            BuildCanvas();
            string movieUrl = MovieUrl();
            if (clip == null && movieUrl == null)
            {
                yield return HoldFallback();
                Finish();
                yield break;
            }

            int width = Mathf.Max(16, Screen.width);
            int height = Mathf.Max(16, Screen.height);
            _target = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32);
            _target.Create();
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 0f;
            _audio.loop = false;
            _player = gameObject.AddComponent<VideoPlayer>();
            _player.playOnAwake = false;
            _player.isLooping = false;
            _player.waitForFirstFrame = true;
            _player.skipOnDrop = true;
            if (clip != null)
            {
                _player.source = VideoSource.VideoClip;
                _player.clip = clip;
            }
            else
            {
                _player.source = VideoSource.Url;
                _player.url = movieUrl;
            }
            _player.renderMode = VideoRenderMode.RenderTexture;
            _player.targetTexture = _target;
            _player.audioOutputMode = VideoAudioOutputMode.AudioSource;
            _player.controlledAudioTrackCount = 1;
            _player.EnableAudioTrack(0, true);
            _player.SetTargetAudioSource(0, _audio);
            _player.errorReceived += OnError;
            _player.loopPointReached += OnEnd;
            _player.Prepare();

            float prepareStart = Time.realtimeSinceStartup;
            while (!_done && !_failed && !_player.isPrepared && Time.realtimeSinceStartup - prepareStart < PrepareLimit)
                yield return null;
            if (_done)
                yield break;
            if (_failed || _player == null || !_player.isPrepared)
            {
                Silence();
                yield return HoldFallback();
                Finish();
                yield break;
            }

            RawImage raw = _videoObject.GetComponent<RawImage>();
            raw.texture = _target;
            _videoObject.SetActive(true);
            _player.Play();
            _playing = true;
            while (!_done && !_failed && !_ended && _player != null && _player.isPlaying && Clock() < AbsoluteLimit)
                yield return null;
            _playing = false;
            if (_done)
                yield break;
            if (_failed)
            {
                Silence();
                yield return HoldFallback();
            }

            Finish();
        }

        IEnumerator HoldFallback()
        {
            if (_done)
                yield break;
            if (_videoObject != null)
                _videoObject.SetActive(false);
            if (_stillObject != null)
            {
                Image image = _stillObject.GetComponent<Image>();
                image.sprite = fallback;
                image.preserveAspect = true;
                _stillObject.SetActive(fallback != null);
            }

            float start = Time.realtimeSinceStartup;
            while (!_done && Time.realtimeSinceStartup - start < FallbackHold)
                yield return null;
        }

        void OnError(VideoPlayer player, string message)
        {
            Debug.LogWarning("[THARVOK] Intro video failed: " + message);
            _failed = true;
        }

        void OnEnd(VideoPlayer player)
        {
            _ended = true;
        }

        void Finish()
        {
            if (_done)
                return;
            _done = true;
            _playing = false;
            Cleanup();
            Action done = _onDone;
            _onDone = null;
            done?.Invoke();
        }

        void Silence()
        {
            _playing = false;
            if (_player != null)
                _player.Stop();
            if (_audio != null)
                _audio.Stop();
        }

        void Cleanup()
        {
            if (_player != null)
            {
                _player.errorReceived -= OnError;
                _player.loopPointReached -= OnEnd;
                _player.Stop();
                _player.targetTexture = null;
                Destroy(_player);
                _player = null;
            }

            if (_audio != null)
            {
                _audio.Stop();
                Destroy(_audio);
                _audio = null;
            }

            if (_target != null)
            {
                _target.Release();
                Destroy(_target);
                _target = null;
            }

            if (_canvas != null)
            {
                Destroy(_canvas);
                _canvas = null;
            }

            if (_ownedEvents != null)
            {
                Destroy(_ownedEvents);
                _ownedEvents = null;
            }
        }

        string MovieUrl()
        {
            if (_stillOnly || clip != null)
                return null;
            string folder = UnityEngine.Application.streamingAssetsPath;
            string webm = System.IO.Path.Combine(folder, "THARVOK_Intro_1080p.webm");
            string mp4 = System.IO.Path.Combine(folder, "THARVOK_Intro_1080p.mp4");
            string path = System.IO.File.Exists(webm) ? webm : System.IO.File.Exists(mp4) ? mp4 : null;
            return path == null ? null : new System.Uri(path).AbsoluteUri;
        }

        float Clock()
        {
            float now = Time.realtimeSinceStartup;
            float held = _paused + (_pausedNow && _pauseStart > 0f ? now - _pauseStart : 0f);
            return now - _t0 - held;
        }

        void BuildCanvas()
        {
            _canvas = new GameObject("TharvokIntro", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = _canvas.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            CanvasScaler scaler = _canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var black = new GameObject("Black", typeof(RectTransform), typeof(Image));
            black.transform.SetParent(_canvas.transform, false);
            Stretch((RectTransform)black.transform);
            Image blackImage = black.GetComponent<Image>();
            blackImage.color = Color.black;
            blackImage.raycastTarget = true;

            _videoObject = new GameObject("Video", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
            _videoObject.transform.SetParent(black.transform, false);
            Stretch((RectTransform)_videoObject.transform);
            AspectRatioFitter videoFit = _videoObject.GetComponent<AspectRatioFitter>();
            videoFit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            videoFit.aspectRatio = 16f / 9f;
            RawImage raw = _videoObject.GetComponent<RawImage>();
            raw.color = Color.white;
            raw.raycastTarget = false;
            _videoObject.SetActive(false);

            _stillObject = new GameObject("Fallback", typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter));
            _stillObject.transform.SetParent(black.transform, false);
            Stretch((RectTransform)_stillObject.transform);
            AspectRatioFitter stillFit = _stillObject.GetComponent<AspectRatioFitter>();
            stillFit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            stillFit.aspectRatio = 16f / 9f;
            Image still = _stillObject.GetComponent<Image>();
            still.color = Color.white;
            still.raycastTarget = false;
            still.preserveAspect = true;
            _stillObject.SetActive(false);

            var safe = new GameObject("Safe", typeof(RectTransform), typeof(SafeAreaFitter));
            safe.transform.SetParent(_canvas.transform, false);
            Stretch((RectTransform)safe.transform);

            _skipObject = new GameObject("Skip", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            _skipObject.transform.SetParent(safe.transform, false);
            RectTransform skipRect = (RectTransform)_skipObject.transform;
            skipRect.anchorMin = new Vector2(1f, 0f);
            skipRect.anchorMax = new Vector2(1f, 0f);
            skipRect.pivot = new Vector2(1f, 0f);
            skipRect.sizeDelta = new Vector2(220f, 112f);
            skipRect.anchoredPosition = new Vector2(-24f, 24f);
            Image skipImage = _skipObject.GetComponent<Image>();
            skipImage.color = new Color(0.08f, 0.07f, 0.06f, 0.82f);
            LayoutElement skipLayout = _skipObject.GetComponent<LayoutElement>();
            skipLayout.minWidth = 180f;
            skipLayout.minHeight = 112f;
            Button button = _skipObject.GetComponent<Button>();
            button.targetGraphic = skipImage;
            button.onClick.AddListener(Skip);

            var labelObject = new GameObject("Label", typeof(RectTransform));
            labelObject.transform.SetParent(_skipObject.transform, false);
            Stretch((RectTransform)labelObject.transform);
            var label = labelObject.AddComponent<TextMeshProUGUI>();
            label.text = Loc.Get("ui.intro.skip");
            label.alignment = TextAlignmentOptions.Center;
            label.fontSize = 32f;
            label.color = new Color(0.93f, 0.9f, 0.84f, 1f);
            label.raycastTarget = false;
            TMP_FontAsset font = ArtSkin.BodyFont(null);
            if (font != null)
                label.font = font;
            _skipObject.SetActive(false);

            if (FindAnyObjectByType<EventSystem>() == null)
            {
                _ownedEvents = new GameObject("IntroEvents", typeof(EventSystem), typeof(InputSystemUIInputModule));
            }
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
