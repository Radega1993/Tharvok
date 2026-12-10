using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Umbral.Presentation.UI
{
    public static class UiFactory
    {
        public static readonly Color Ink = new Color(0.91f, 0.84f, 0.68f, 1f);
        public static readonly Color Panel = new Color(0.08f, 0.07f, 0.05f, 0.96f);
        public static readonly Color ButtonColor = new Color(0.18f, 0.15f, 0.12f, 1f);

        public static TMP_FontAsset FindFont()
        {
            TMP_FontAsset body = ArtSkin.BodyFont(null);
            if (body != null)
                return body;
            TMP_Text sample = Object.FindAnyObjectByType<TMP_Text>();
            if (sample != null && sample.font != null)
                return sample.font;
            return TMP_Settings.defaultFontAsset;
        }

        public static Canvas SceneCanvas()
        {
            Scene active = SceneManager.GetActiveScene();
            Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            Canvas fallback = null;
            for (int i = 0; i < canvases.Length; i++)
            {
                Canvas canvas = canvases[i];
                if (canvas == null || !canvas.isRootCanvas || canvas.gameObject.name == "SoundChipCanvas")
                    continue;
                if (!canvas.gameObject.scene.IsValid() || canvas.gameObject.scene != active)
                    continue;
                if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                    return canvas;
                if (fallback == null)
                    fallback = canvas;
            }

            return fallback;
        }

        public static void ClearSoundChipOverlays()
        {
            GameObject chip = GameObject.Find("SoundChipCanvas");
            if (chip == null)
                return;
            for (int i = chip.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = chip.transform.GetChild(i);
                if (child.name == "SoundLevel")
                    continue;
                Object.Destroy(child.gameObject);
            }
        }

        public static void Raise(GameObject go, int order)
        {
            if (go == null)
                return;
            Canvas canvas = go.GetComponent<Canvas>();
            if (canvas == null)
                canvas = go.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = order;
            if (go.GetComponent<GraphicRaycaster>() == null)
                go.AddComponent<GraphicRaycaster>();
        }

        public static Transform Stack(RectTransform panel)
        {
            var body = new GameObject("Body", typeof(RectTransform));
            body.transform.SetParent(panel, false);
            var rect = body.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(24f, 24f);
            rect.offsetMax = new Vector2(-24f, -24f);
            var image = body.AddComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0.01f);
            image.raycastTarget = true;
            var layout = body.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return body.transform;
        }

        public static RectTransform Full(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var image = go.AddComponent<Image>();
            image.color = Panel;
            ArtSkin.Panel(image);
            return rect;
        }

        public static Transform Column(Transform parent)
        {
            var viewport = new GameObject("Viewport", typeof(RectTransform));
            viewport.transform.SetParent(parent, false);
            var viewRect = viewport.GetComponent<RectTransform>();
            viewRect.anchorMin = Vector2.zero;
            viewRect.anchorMax = Vector2.one;
            viewRect.offsetMin = new Vector2(24f, 24f);
            viewRect.offsetMax = new Vector2(-24f, -24f);
            viewport.AddComponent<RectMask2D>();
            viewport.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f);
            var scroll = viewport.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            var content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(viewport.transform, false);
            var contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(0f, 0f);
            var layout = content.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = content.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewRect;
            scroll.content = contentRect;
            return content.transform;
        }

        public static TMP_Text Label(string name, Transform parent, TMP_FontAsset font, string value)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = value;
            text.fontSize = 28f;
            text.enableAutoSizing = true;
            text.fontSizeMin = 16f;
            text.fontSizeMax = 32f;
            text.color = Ink;
            text.alignment = TextAlignmentOptions.Center;
            text.enableWordWrapping = true;
            text.raycastTarget = false;
            var layout = go.AddComponent<LayoutElement>();
            layout.minHeight = 72f;
            layout.preferredHeight = 72f;
            return text;
        }

        public static Button Button(string name, Transform parent, TMP_FontAsset font, string caption, UnityAction action)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = ButtonColor;
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = ButtonColor;
            colors.highlightedColor = new Color(0.36f, 0.28f, 0.16f, 1f);
            colors.pressedColor = new Color(0.48f, 0.36f, 0.18f, 1f);
            colors.selectedColor = colors.highlightedColor;
            button.colors = colors;
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.Automatic;
            button.navigation = navigation;
            ArtSkin.ButtonFace(image, button);
            button.onClick.AddListener(ArtAudio.Click);
            button.onClick.AddListener(action);
            float height = UiMetrics.ButtonHeight;
            var layout = go.AddComponent<LayoutElement>();
            layout.minHeight = height;
            layout.preferredHeight = height;
            layout.flexibleWidth = 1f;
            var labelObject = new GameObject("Label", typeof(RectTransform));
            labelObject.transform.SetParent(go.transform, false);
            var rect = labelObject.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(12f, 8f);
            rect.offsetMax = new Vector2(-12f, -8f);
            var text = labelObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = caption;
            text.fontSize = 24f * UiMetrics.TextScale;
            text.enableAutoSizing = true;
            text.fontSizeMin = 16f;
            text.fontSizeMax = 28f * UiMetrics.TextScale;
            text.color = Ink;
            text.alignment = TextAlignmentOptions.Center;
            text.enableWordWrapping = true;
            text.raycastTarget = false;
            return button;
        }

        public static Button Card(string name, Transform parent, TMP_FontAsset font, string caption, Sprite portrait, UnityAction action)
        {
            Button button = Button(name, parent, font, caption, action);
            if (portrait == null)
                return button;
            var face = new GameObject("Portrait", typeof(RectTransform));
            face.transform.SetParent(button.transform, false);
            var rect = face.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(88f, 88f);
            rect.anchoredPosition = new Vector2(8f, 0f);
            var image = face.AddComponent<Image>();
            image.sprite = portrait;
            image.preserveAspect = true;
            image.raycastTarget = false;
            TMP_Text label = button.GetComponentInChildren<TMP_Text>();
            if (label != null)
                label.rectTransform.offsetMin = new Vector2(104f, 6f);
            return button;
        }

        public static void ShowPortrait(Button button, Sprite sprite)
        {
            if (button == null || sprite == null)
                return;
            var face = new GameObject("ClassFace", typeof(RectTransform));
            face.transform.SetParent(button.transform, false);
            face.transform.SetAsFirstSibling();
            var rect = face.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(112f, 112f);
            rect.anchoredPosition = new Vector2(16f, 0f);
            var image = face.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            TMP_Text label = button.GetComponentInChildren<TMP_Text>();
            if (label == null)
                return;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.fontSizeMin = 15f;
            label.fontSizeMax = 22f * UiMetrics.TextScale;
            var labelRect = label.rectTransform;
            labelRect.offsetMin = new Vector2(144f, 10f);
            labelRect.offsetMax = new Vector2(-18f, -10f);
        }
    }
}
