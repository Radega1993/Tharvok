using TMPro;
using Umbral.Infrastructure.UnityAdapters;
using UnityEngine;
using UnityEngine.UI;

namespace Umbral.Presentation.UI
{
    /// <summary>
    /// Visual skin. Sprites and clips only; it does not read or change combat rules.
    /// </summary>
    public static class ArtSkin
    {
        static UmbralAssetCatalog _catalog;

        public static UmbralAssetCatalog Catalog
        {
            get
            {
                if (_catalog == null)
                    _catalog = Resources.Load<UmbralAssetCatalog>("Umbral/UmbralAssetCatalog");
                return _catalog;
            }
        }

        public static Sprite Sprite(string group, string id)
        {
            return Catalog != null ? Catalog.FindSprite(group, id) : null;
        }

        public static TMP_FontAsset BodyFont(TMP_FontAsset fallback)
        {
            TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Umbral/NotoSans");
            return font != null ? font : fallback;
        }

        public static TMP_FontAsset TitleFont(TMP_FontAsset fallback)
        {
            TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Umbral/NotoSerif");
            return font != null ? font : BodyFont(fallback);
        }

        public static void Panel(Image image)
        {
            Dress(image, Sprite("ui", "panel_dark") ?? Sprite("ui", "panel"));
        }

        public static void ButtonFace(Image image, Button button)
        {
            Sprite normal = Sprite("ui", "button_normal");
            if (image == null || button == null || normal == null)
                return;
            image.sprite = normal;
            image.type = Image.Type.Sliced;
            image.color = Color.white;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.95f, 0.84f, 1f);
            colors.pressedColor = new Color(0.78f, 0.7f, 0.56f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(0.45f, 0.42f, 0.38f, 0.65f);
            button.colors = colors;
            var state = button.spriteState;
            state.highlightedSprite = Sprite("ui", "button_hover");
            state.pressedSprite = Sprite("ui", "button_pressed");
            state.selectedSprite = Sprite("ui", "button_focus");
            state.disabledSprite = Sprite("ui", "button_disabled");
            button.spriteState = state;
        }

        public static void Fill(Image image, string group, string id)
        {
            Dress(image, Sprite(group, id));
            if (image != null && image.sprite != null)
                image.type = Image.Type.Simple;
        }

        static void Dress(Image image, Sprite sprite)
        {
            if (image == null || sprite == null)
                return;
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = Color.white;
        }
    }
}
