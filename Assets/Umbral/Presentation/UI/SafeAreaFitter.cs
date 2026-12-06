using UnityEngine;

namespace Umbral.Presentation.UI
{
    /// <summary>
    /// Pins a stretch-anchored rect to Screen.safeArea. Safe to use with mouse and touch.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        RectTransform _rect;
        Rect _lastSafe;
        int _lastWidth;
        int _lastHeight;

        void Awake()
        {
            _rect = (RectTransform)transform;
            Apply();
        }

        void Update()
        {
            if (_lastSafe != Screen.safeArea || _lastWidth != Screen.width || _lastHeight != Screen.height)
                Apply();
        }

        public void Apply()
        {
            if (_rect == null)
                _rect = (RectTransform)transform;
            _lastSafe = Screen.safeArea;
            _lastWidth = Screen.width;
            _lastHeight = Mathf.Max(1, Screen.height);
            float width = Mathf.Max(1, Screen.width);
            float height = Mathf.Max(1, _lastHeight);
            var area = Screen.safeArea;
            _rect.anchorMin = new Vector2(area.xMin / width, area.yMin / height);
            _rect.anchorMax = new Vector2(area.xMax / width, area.yMax / height);
            _rect.offsetMin = Vector2.zero;
            _rect.offsetMax = Vector2.zero;
        }
    }
}
