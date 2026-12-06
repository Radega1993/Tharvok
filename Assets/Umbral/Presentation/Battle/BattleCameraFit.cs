using UnityEngine;

namespace Umbral.Presentation.Battle
{
    /// <summary>
    /// Frames a fixed tile map without cropping it on 4:3 or stretching it on wide screens.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class BattleCameraFit : MonoBehaviour
    {
        [SerializeField] int mapWidth = 20;
        [SerializeField] int mapHeight = 12;
        Camera _camera;
        float _lastAspect;
        int _lastWidth;
        int _lastHeight;
        Rect _viewport = new Rect(0f, 0f, 1f, 1f);

        void Awake()
        {
            _camera = GetComponent<Camera>();
            _camera.orthographic = true;
            Apply();
        }

        void Update()
        {
            if (_camera.aspect != _lastAspect || Screen.width != _lastWidth || Screen.height != _lastHeight)
                Apply();
        }

        public void SetMap(int width, int height)
        {
            mapWidth = width;
            mapHeight = height;
            Apply();
        }

        public void SetViewport(Rect normalized)
        {
            _viewport = normalized;
            Apply();
        }

        public void Apply()
        {
            if (_camera == null)
                _camera = GetComponent<Camera>();
            _camera.rect = _viewport;
            _camera.backgroundColor = new Color(0.08f, 0.07f, 0.06f, 1f);
            float width = Mathf.Max(1, _camera.pixelWidth);
            float height = Mathf.Max(1, _camera.pixelHeight);
            _lastAspect = Mathf.Max(0.01f, width / height);
            _lastWidth = Screen.width;
            _lastHeight = Screen.height;
            float halfHeight = mapHeight * 0.5f;
            float halfWidth = mapWidth * 0.5f;
            float sizeForWidth = halfWidth / _lastAspect;
            _camera.orthographicSize = Mathf.Max(halfHeight, sizeForWidth);
            transform.position = new Vector3(mapWidth * 0.5f, mapHeight * 0.5f, -10f);
        }
    }
}
