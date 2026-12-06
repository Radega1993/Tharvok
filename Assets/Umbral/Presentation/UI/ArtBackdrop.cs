using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Umbral.Presentation.UI
{
    /// <summary>
    /// Paints the menu landscape behind the existing buttons.
    /// </summary>
    public static class ArtBackdrop
    {
        public static void Show(TMP_Text title)
        {
            if (title != null)
                title.font = ArtSkin.TitleFont(title.font);
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas == null || canvas.transform.Find("MenuArt") != null)
                return;
            Sprite background = ArtSkin.Sprite("ui", "menu_background");
            if (background == null)
                return;
            var go = new GameObject("MenuArt", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            go.transform.SetAsFirstSibling();
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var image = go.AddComponent<Image>();
            image.sprite = background;
            image.preserveAspect = false;
            image.raycastTarget = false;
            image.color = Color.white;
        }
    }
}
