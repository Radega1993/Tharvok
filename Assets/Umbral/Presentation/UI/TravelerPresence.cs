using System.Collections.Generic;
using System.Globalization;
using TMPro;
using Umbral.Application.Catalog;
using Umbral.Application.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace Umbral.Presentation.UI
{
    /// <summary>
    /// The visible crumbs of the hidden travelers: the anvil, the paws, the crow and the codex page.
    /// </summary>
    public static class TravelerPresence
    {
        static readonly List<float> ForgeTaps = new List<float>();
        static int _oathStep;
        static int _crow;

        public static bool Arrive(string id, TMP_Text status)
        {
            ProfileState profile = ProfileService.Profile;
            if (profile == null || !HiddenTravelers.TryGrant(profile, id))
                return false;
            ProfileService.Save();
            string quote = Loc.Get("ui.traveler.quote." + id);
            if (status != null)
                status.text = quote;
            RecruitedHero hero = profile.Heroes[profile.Heroes.Count - 1];
            TavernMoments.Reveal(hero, profile, quote);
            return true;
        }

        public static void TapAnvil(CatalogDocument catalog, TMP_Text status)
        {
            ProfileState profile = ProfileService.Profile;
            if (profile == null || HiddenTravelers.Has(profile, HiddenTravelers.Forge))
                return;
            ArtAudio.Click();
            float now = Time.unscaledTime;
            if (ForgeTaps.Count > 0 && now - ForgeTaps[ForgeTaps.Count - 1] > 3.4f)
                ForgeTaps.Clear();
            ForgeTaps.Add(now);
            if (ForgeTaps.Count < 5)
                return;
            var gaps = new double[4];
            int start = ForgeTaps.Count - 5;
            for (int i = 0; i < 4; i++)
                gaps[i] = ForgeTaps[start + i + 1] - ForgeTaps[start + i];
            ForgeTaps.Clear();
            if (!HiddenTravelers.ForgeMatches(gaps))
                return;
            ArtAudio.Cue("hit");
            Arrive(HiddenTravelers.Forge, status);
        }

        public static void TapPaw(int index, TMP_Text status)
        {
            ProfileState profile = ProfileService.Profile;
            if (profile == null || HiddenTravelers.Has(profile, HiddenTravelers.Shadow))
                return;
            if (index != profile.TravelerPaw)
                return;
            bool done = HiddenTravelers.TapPaw(profile, index);
            ProfileService.Save();
            if (!done)
                return;
            Arrive(HiddenTravelers.Shadow, status);
        }

        public static void PlacePaw(RectTransform parent, int index, TMP_Text status)
        {
        }

        public static void OnMainMenu(TMP_Text status)
        {
            Canvas canvas = UiFactory.SceneCanvas();
            if (canvas == null)
                return;
            PlacePaw(canvas.transform as RectTransform, 0, status);
            PlaceBadge(canvas.transform as RectTransform);
            if (HiddenTravelers.Has(ProfileService.Profile, HiddenTravelers.Horizon) || GameObject.Find("TravelerCrow") != null)
                return;
            var crow = new GameObject("TravelerCrow", typeof(RectTransform));
            crow.transform.SetParent(canvas.transform, false);
            crow.AddComponent<TravelerCrow>().Status = status;
        }

        public static void TapBanner(CatalogDocument catalog, TMP_Text status)
        {
            ProfileState profile = ProfileService.Profile;
            if (profile == null || !HiddenTravelers.WordsReady(profile) || HiddenTravelers.Has(profile, HiddenTravelers.Oath))
                return;
            _oathStep = 0;
            Transform parent = CanvasParent();
            if (parent == null)
                return;
            RectTransform root = UiFactory.Full("OathOverlay", parent);
            UiFactory.Raise(root.gameObject, 60);
            var shade = root.gameObject.AddComponent<Image>();
            shade.color = new Color(0.04f, 0.04f, 0.03f, 0.72f);
            Transform column = UiFactory.Column(root);
            TMP_FontAsset font = UiFactory.FindFont();
            UiFactory.Label("OathPrompt", column, font, Loc.Get("ui.traveler.oath.prompt"));
            string[] words = { Loc.Get("ui.traveler.word.honor"), Loc.Get("ui.traveler.word.valor"), Loc.Get("ui.traveler.word.loyalty") };
            for (int i = 0; i < words.Length; i++)
            {
                int choice = i;
                UiFactory.Button("OathWord_" + i.ToString(CultureInfo.InvariantCulture), column, font, words[i], () => ChooseOath(choice, catalog, status));
            }

            UiFactory.Button("OathClose", column, font, Loc.Get("ui.common.cancel"), () =>
            {
                Object.Destroy(root.gameObject);
            });
        }

        public static void AppendCodex(Transform column, CatalogDocument catalog, TMP_FontAsset font)
        {
            if (column == null || catalog == null)
                return;
            ProfileState profile = ProfileService.Profile;
            string[] routes = { "pass", "forest", "ridge" };
            for (int i = 0; i < routes.Length; i++)
            {
                string routeId = routes[i];
                string name = routeId;
                if (catalog.Routes != null)
                {
                    for (int r = 0; r < catalog.Routes.Count; r++)
                    {
                        if (catalog.Routes[r] != null && catalog.Routes[r].Id == routeId)
                            name = catalog.Routes[r].Name;
                    }
                }

                bool known = HiddenTravelers.WordKnown(profile, routeId);
                string word = routeId == "pass" ? Loc.Get("ui.traveler.word.honor") : routeId == "forest" ? Loc.Get("ui.traveler.word.valor") : Loc.Get("ui.traveler.word.loyalty");
                string caption = known ? name + "\n" + word : name;
                UiFactory.Button("CodexRoute_" + routeId, column, font, caption, () =>
                {
                    HiddenTravelers.NoteWord(profile, routeId);
                    if (profile != null)
                        ProfileService.Save();
                    MenuPanels.Codex(catalog);
                });
            }

            if (HiddenTravelers.Found(profile) < 1)
                return;
            UiFactory.Label("TravelerCodexTitle", column, font, Loc.Get("ui.traveler.codex.title"));
            UiFactory.Label("TravelerCodexLead", column, font, Loc.Get("ui.traveler.codex.lead"));
            UiFactory.Label("TravelerCodexCount", column, font, string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.traveler.codex.count"), HiddenTravelers.Found(profile)));
            UiFactory.Label("TravelerCodexAwait", column, font, Loc.Get("ui.traveler.codex.await"));
            IList<string> ids = HiddenTravelers.Ids;
            for (int i = 0; i < ids.Count; i++)
            {
                string id = ids[i];
                string line = (i + 1).ToString(CultureInfo.InvariantCulture) + ".  ";
                if (HiddenTravelers.Has(profile, id))
                    line += (id == HiddenTravelers.Goblin ? Loc.Get("ui.race.goblin") : HiddenTravelers.NameOf(id)) + "\n" + Loc.Get("ui.traveler.hint." + id);
                else
                    line += Loc.Get("ui.traveler.codex.hidden");
                UiFactory.Label("TravelerCodex_" + id, column, font, line);
            }

            if (profile != null && profile.TravelerTitle)
                UiFactory.Label("TravelerCodexTitleOwned", column, font, Loc.Get("ui.traveler.title"));
        }

        public static void Frame(GameObject logo)
        {
            if (logo == null || ProfileService.Profile == null || !ProfileService.Profile.TravelerTitle)
                return;
            if (logo.GetComponent<Outline>() != null)
                return;
            Outline outline = logo.AddComponent<Outline>();
            outline.effectColor = new Color(0.94f, 0.76f, 0.36f, 0.95f);
            outline.effectDistance = new Vector2(2.5f, -2.5f);
        }

        static void ChooseOath(int choice, CatalogDocument catalog, TMP_Text status)
        {
            _oathStep = HiddenTravelers.Advance(_oathStep, choice, HiddenTravelers.OathOrder);
            if (_oathStep < HiddenTravelers.OathOrder.Length)
                return;
            GameObject overlay = GameObject.Find("OathOverlay");
            if (overlay != null)
                Object.Destroy(overlay);
            Arrive(HiddenTravelers.Oath, status);
        }

        static void PlaceBadge(RectTransform parent)
        {
            if (parent == null || ProfileService.Profile == null || !ProfileService.Profile.TravelerTitle)
                return;
            if (parent.Find("TravelerBadge") != null)
                return;
            var go = new GameObject("TravelerBadge", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -12f);
            rect.sizeDelta = new Vector2(760f, 36f);
            var label = go.AddComponent<TextMeshProUGUI>();
            label.font = UiFactory.FindFont();
            label.fontSize = 18f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(0.94f, 0.76f, 0.36f, 0.9f);
            label.text = Loc.Get("ui.traveler.title");
            label.raycastTarget = false;
        }

        static Button Mark(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.sizeDelta = size;
            var image = go.AddComponent<Image>();
            image.color = color;
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            return button;
        }

        static Transform CanvasParent()
        {
            Canvas canvas = UiFactory.SceneCanvas();
            return canvas != null ? canvas.transform : null;
        }

        public static void NoteCrow(TMP_Text status)
        {
            _crow++;
            if (_crow < 3)
                return;
            _crow = 0;
            GameObject crow = GameObject.Find("TravelerCrow");
            if (crow != null)
                Object.Destroy(crow);
            Arrive(HiddenTravelers.Horizon, status);
        }
    }

    /// <summary>A small bird that changes tower until it has been found three times.</summary>
    public sealed class TravelerCrow : MonoBehaviour
    {
        static readonly Vector2[] Towers =
        {
            new Vector2(0.18f, 0.78f),
            new Vector2(0.72f, 0.82f),
            new Vector2(0.46f, 0.7f)
        };

        public TMP_Text Status;
        float _showAt;
        int _tower;
        bool _shown;

        void Awake()
        {
            _showAt = Time.unscaledTime + 9f;
        }

        void Update()
        {
            if (_shown || Time.unscaledTime < _showAt)
                return;
            _shown = true;
            var rect = GetComponent<RectTransform>();
            if (rect == null)
                rect = gameObject.AddComponent<RectTransform>();
            rect.anchorMin = Towers[_tower];
            rect.anchorMax = Towers[_tower];
            rect.sizeDelta = new Vector2(52f, 40f);
            var image = gameObject.AddComponent<Image>();
            image.color = new Color(0.08f, 0.07f, 0.06f, 0.82f);
            var button = gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(Hop);
        }

        void Hop()
        {
            ArtAudio.Click();
            TravelerPresence.NoteCrow(Status);
            if (this == null)
                return;
            _tower = (_tower + 1) % Towers.Length;
            var rect = (RectTransform)transform;
            rect.anchorMin = Towers[_tower];
            rect.anchorMax = Towers[_tower];
        }
    }
}
