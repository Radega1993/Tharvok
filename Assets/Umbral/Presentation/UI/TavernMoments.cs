using System.Globalization;
using TMPro;
using Umbral.Application.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace Umbral.Presentation.UI
{
    public static class TavernMoments
    {
        public static void Dismiss()
        {
            Destroy("PurchaseNotice");
            Destroy("RecruitReveal");
        }

        public static void Bought(string itemName, string effect)
        {
            Dismiss();
            Transform parent = CanvasParent();
            if (parent == null)
                return;
            RectTransform root = Dim("PurchaseNotice", parent);
            RectTransform panel = CenterPanel(root, 760f, 420f);
            TMP_FontAsset font = UiFactory.FindFont();
            Transform column = Stack(panel);
            UiFactory.Label("PurchaseTitle", column, font, Loc.Get("ui.tavern.bought"));
            string body = string.IsNullOrEmpty(effect) ? itemName : itemName + "\n" + effect;
            UiFactory.Label("PurchaseBody", column, font, body);
            UiFactory.Button("PurchaseClose", column, font, Loc.Get("ui.common.confirm"), Dismiss);
        }

        public static void Reveal(RecruitedHero hero, ProfileState profile)
        {
            Reveal(hero, profile, null);
        }

        public static void Reveal(RecruitedHero hero, ProfileState profile, string quote)
        {
            if (hero == null)
                return;
            Dismiss();
            Transform parent = CanvasParent();
            if (parent == null)
                return;
            RectTransform root = Dim("RecruitReveal", parent);
            TMP_FontAsset font = UiFactory.FindFont();
            var portraitObject = new GameObject("RevealPortrait", typeof(RectTransform));
            portraitObject.transform.SetParent(root, false);
            var portraitRect = portraitObject.GetComponent<RectTransform>();
            portraitRect.anchorMin = new Vector2(0.5f, 0.58f);
            portraitRect.anchorMax = new Vector2(0.5f, 0.58f);
            portraitRect.pivot = new Vector2(0.5f, 0.5f);
            portraitRect.sizeDelta = new Vector2(360f, 360f);
            var image = portraitObject.AddComponent<Image>();
            image.sprite = ArtBindings.Character(hero.RaceId, hero.Level, hero.ClassId, hero.SpecializationId);
            image.preserveAspect = true;
            image.raycastTarget = false;
            portraitRect.localScale = new Vector3(0.2f, 0.2f, 1f);

            string name = string.IsNullOrEmpty(hero.Name) ? Loc.Get("ui.race." + hero.RaceId) : hero.Name;
            if (V1ContentReady(hero.RaceId, out string raceName))
                name = string.IsNullOrEmpty(hero.Name) ? raceName : hero.Name;
            string sheet = name + "\n"
                + string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.company.level"), hero.Level) + "\n"
                + raceName + "\n"
                + ClassLine(hero) + "\n"
                + "F " + TavernBook.PhysicalOf(profile, hero).ToString(CultureInfo.InvariantCulture)
                + " · M " + TavernBook.MagicOf(profile, hero).ToString(CultureInfo.InvariantCulture) + "\n"
                + string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.guild.power"), TavernBook.PhysicalOf(profile, hero) + TavernBook.MagicOf(profile, hero)) + "\n"
                + hero.CooldownSeconds.ToString("0.##", CultureInfo.InvariantCulture) + " s · "
                + hero.RangeTiles.ToString("0.#", CultureInfo.InvariantCulture);
            var statsObject = new GameObject("TavernHero_" + hero.Id, typeof(RectTransform));
            statsObject.transform.SetParent(root, false);
            var statsRect = statsObject.GetComponent<RectTransform>();
            statsRect.anchorMin = new Vector2(0.5f, 0.22f);
            statsRect.anchorMax = new Vector2(0.5f, 0.22f);
            statsRect.pivot = new Vector2(0.5f, 0.5f);
            statsRect.sizeDelta = new Vector2(720f, 280f);
            var stats = statsObject.AddComponent<TextMeshProUGUI>();
            stats.font = font;
            stats.text = (string.IsNullOrEmpty(quote) ? Loc.Get("ui.tavern.reveal") : quote) + "\n" + sheet;
            stats.fontSize = 32f;
            stats.alignment = TextAlignmentOptions.Center;
            stats.color = UiFactory.Ink;
            stats.raycastTarget = false;
            var group = statsObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;

            var motion = root.gameObject.AddComponent<RevealMotion>();
            motion.Portrait = portraitRect;
            motion.Stats = group;

            var button = UiFactory.Button("RevealClose", root, font, Loc.Get("ui.common.confirm"), Dismiss);
            var buttonRect = button.GetComponent<RectTransform>();
            buttonRect.anchorMin = new Vector2(0.5f, 0f);
            buttonRect.anchorMax = new Vector2(0.5f, 0f);
            buttonRect.pivot = new Vector2(0.5f, 0f);
            buttonRect.anchoredPosition = new Vector2(0f, 36f);
            buttonRect.sizeDelta = new Vector2(480f, UiMetrics.ButtonHeight);
        }

        static bool V1ContentReady(string raceId, out string raceName)
        {
            raceName = Loc.Get("ui.race." + raceId);
            if (!Umbral.Application.Content.V1Content.IsLoaded)
                return false;
            var race = Umbral.Application.Content.V1Content.FindRace(raceId);
            if (race == null || string.IsNullOrEmpty(race.Name))
                return false;
            raceName = race.Name;
            return true;
        }

        static string ClassLine(RecruitedHero hero)
        {
            if (hero == null || string.IsNullOrEmpty(hero.ClassId))
                return Loc.Get("ui.tavern.noclass");
            var card = Umbral.Application.Content.V1Content.IsLoaded
                ? Umbral.Application.Content.V1Content.FindClass(hero.ClassId)
                : null;
            if (card != null && !string.IsNullOrEmpty(card.Name))
                return card.Name;
            return Loc.Get("ui.class." + hero.ClassId);
        }

        static Transform CanvasParent()
        {
            Canvas canvas = UiFactory.SceneCanvas();
            return canvas != null ? canvas.transform : null;
        }

        static RectTransform Dim(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.transform.SetAsLastSibling();
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var image = go.AddComponent<Image>();
            image.color = new Color(0.02f, 0.02f, 0.02f, 0.78f);
            image.raycastTarget = true;
            UiFactory.Raise(go, 55);
            return rect;
        }

        static RectTransform CenterPanel(RectTransform parent, float width, float height)
        {
            var go = new GameObject("Panel", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(width, height);
            var image = go.AddComponent<Image>();
            image.color = new Color(0.08f, 0.07f, 0.05f, 0.98f);
            ArtSkin.Panel(image);
            return rect;
        }

        static Transform Stack(RectTransform panel)
        {
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(28, 28, 24, 24);
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return panel;
        }

        static void Destroy(string name)
        {
            GameObject existing = GameObject.Find(name);
            if (existing == null)
                return;
            existing.SetActive(false);
            Object.Destroy(existing);
        }

        sealed class RevealMotion : MonoBehaviour
        {
            public RectTransform Portrait;
            public CanvasGroup Stats;
            float _time;

            void Update()
            {
                _time += Time.unscaledDeltaTime;
                if (Portrait != null)
                {
                    float u = Mathf.Clamp01(_time / 0.55f);
                    float scale = u < 0.75f
                        ? Mathf.Lerp(0.2f, 1.08f, Mathf.SmoothStep(0f, 1f, u / 0.75f))
                        : Mathf.Lerp(1.08f, 1f, (u - 0.75f) / 0.25f);
                    Portrait.localScale = new Vector3(scale, scale, 1f);
                }

                if (Stats != null)
                    Stats.alpha = Mathf.Clamp01((_time - 0.22f) / 0.35f);
            }
        }
    }
}
