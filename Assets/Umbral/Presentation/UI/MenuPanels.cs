using System.Collections.Generic;
using System.Globalization;
using TMPro;
using Umbral.Application.Catalog;
using Umbral.Application.Content;
using Umbral.Application.Progression;
using Umbral.Domain.Content;
using Umbral.Domain.Progression;
using Umbral.Infrastructure.UnityAdapters;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Umbral.Presentation.UI
{
    public static class MenuPanels
    {
        static string _companyFilter = string.Empty;
        static string _companySelection = string.Empty;
        static string _classHeroId = string.Empty;
        static string _shopSlot = "weapon";
        static string _guildHeroId = string.Empty;
        static string _guildRace = string.Empty;
        static string _guildSort = "level";
        static bool _fromGuild;
        static bool _trainingGate;
        static bool _pickingSpec;
        static int _oroTaps;

        public static void Close()
        {
            TavernMoments.Dismiss();
            GameObject existing = GameObject.Find("MenuOverlay");
            if (existing == null)
                return;
            existing.SetActive(false);
            Object.Destroy(existing);
        }

        public static void Campaign(CatalogDocument catalog, TMP_Text status)
        {
            Transform column = Open();
            TMP_FontAsset font = UiFactory.FindFont();
            UiFactory.Label("CampaignTitle", column, font, Loc.Get("ui.campaign.pick"));
            var row = new GameObject("MapRow", typeof(RectTransform));
            row.transform.SetParent(column, false);
            var flow = row.AddComponent<HorizontalLayoutGroup>();
            flow.spacing = 18f;
            flow.padding = new RectOffset(8, 8, 8, 8);
            flow.childAlignment = TextAnchor.UpperCenter;
            flow.childControlWidth = true;
            flow.childControlHeight = true;
            flow.childForceExpandWidth = true;
            flow.childForceExpandHeight = true;
            var rowLayout = row.AddComponent<LayoutElement>();
            rowLayout.minHeight = 520f;
            rowLayout.preferredHeight = 560f;
            rowLayout.flexibleWidth = 1f;
            ProfileState profile = ProfileService.Profile;
            for (int i = 0; i < catalog.Routes.Count; i++)
            {
                RouteDefinition route = catalog.Routes[i];
                int need = CampaignPlan.IsLoaded ? CampaignPlan.RequiredStars(route.Id) : 0;
                bool open = profile != null && (CampaignPlan.IsLoaded
                    ? profile.Stars >= need
                    : CampaignBook.RouteUnlocked(route.RouteIndex, profile.CompletedRoutes));
                int stars = StarsOnRoute(profile, route.Id);
                string routeId = route.Id;
                int index = route.RouteIndex;
                RouteCard(row.transform, font, route, stars, open, need, () => StartRoute(catalog, routeId, index, open, status));
            }

            UiFactory.Button("CampaignBack", column, font, Loc.Get("ui.common.back"), Close);
        }

        static void RouteCard(Transform parent, TMP_FontAsset font, RouteDefinition route, int stars, bool open, int need, UnityAction action)
        {
            var go = new GameObject("Route_" + route.Id, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var frame = go.AddComponent<Image>();
            frame.color = new Color(0.1f, 0.09f, 0.07f, 1f);
            var button = go.AddComponent<Button>();
            button.targetGraphic = frame;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.94f, 0.78f, 1f);
            colors.pressedColor = new Color(0.78f, 0.68f, 0.48f, 1f);
            colors.selectedColor = colors.highlightedColor;
            button.colors = colors;
            button.onClick.AddListener(ArtAudio.Click);
            button.onClick.AddListener(action);
            var layout = go.AddComponent<LayoutElement>();
            layout.minWidth = 280f;
            layout.minHeight = 480f;
            layout.flexibleWidth = 1f;

            var mapObject = new GameObject("Map", typeof(RectTransform));
            mapObject.transform.SetParent(go.transform, false);
            var mapRect = mapObject.GetComponent<RectTransform>();
            mapRect.anchorMin = Vector2.zero;
            mapRect.anchorMax = Vector2.one;
            mapRect.offsetMin = new Vector2(12f, 118f);
            mapRect.offsetMax = new Vector2(-12f, -12f);
            var map = mapObject.AddComponent<Image>();
            map.sprite = ArtSkin.Sprite("ui", "map_" + route.Id);
            map.preserveAspect = true;
            map.raycastTarget = false;
            map.color = open ? Color.white : new Color(0.72f, 0.72f, 0.72f, 1f);

            var starsObject = new GameObject("Stars", typeof(RectTransform));
            starsObject.transform.SetParent(go.transform, false);
            var starsRect = starsObject.GetComponent<RectTransform>();
            starsRect.anchorMin = new Vector2(0f, 0f);
            starsRect.anchorMax = new Vector2(1f, 0f);
            starsRect.pivot = new Vector2(0.5f, 0f);
            starsRect.anchoredPosition = new Vector2(0f, 62f);
            starsRect.sizeDelta = new Vector2(-16f, 36f);
            var starRow = starsObject.AddComponent<HorizontalLayoutGroup>();
            starRow.childAlignment = TextAnchor.MiddleCenter;
            starRow.spacing = 4f;
            starRow.childControlWidth = false;
            starRow.childControlHeight = false;
            starRow.childForceExpandWidth = false;
            starRow.childForceExpandHeight = false;
            Sprite star = StarSprite();
            int shown = stars < 0 ? 0 : (stars > 10 ? 10 : stars);
            for (int s = 0; s < 10; s++)
            {
                var pip = new GameObject("Star_" + s.ToString(CultureInfo.InvariantCulture), typeof(RectTransform));
                pip.transform.SetParent(starsObject.transform, false);
                var pipRect = pip.GetComponent<RectTransform>();
                pipRect.sizeDelta = new Vector2(28f, 28f);
                var pipImage = pip.AddComponent<Image>();
                pipImage.sprite = star;
                pipImage.raycastTarget = false;
                pipImage.color = s < shown
                    ? new Color(0.91f, 0.75f, 0.32f, 1f)
                    : new Color(0.34f, 0.3f, 0.24f, 1f);
            }

            var nameObject = new GameObject("Name", typeof(RectTransform));
            nameObject.transform.SetParent(go.transform, false);
            var nameRect = nameObject.GetComponent<RectTransform>();
            nameRect.anchorMin = new Vector2(0f, 0f);
            nameRect.anchorMax = new Vector2(1f, 0f);
            nameRect.pivot = new Vector2(0.5f, 0f);
            nameRect.anchoredPosition = new Vector2(0f, 8f);
            nameRect.sizeDelta = new Vector2(-16f, 52f);
            var name = nameObject.AddComponent<TextMeshProUGUI>();
            name.font = font;
            name.text = open || need <= 0
                ? route.Name
                : route.Name + "\n" + string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.campaign.need"), need);
            name.fontSize = 20f;
            name.enableAutoSizing = true;
            name.fontSizeMin = 14f;
            name.fontSizeMax = 22f;
            name.alignment = TextAlignmentOptions.Center;
            name.color = open ? UiFactory.Ink : new Color(0.72f, 0.62f, 0.42f, 1f);
            name.raycastTarget = false;
        }

        static int StarsOnRoute(ProfileState profile, string routeId)
        {
            if (profile == null || profile.CampaignClears == null || !CampaignPlan.IsLoaded)
                return 0;
            int count = 0;
            string prefix = routeId + ":";
            for (int i = 0; i < profile.CampaignClears.Count; i++)
            {
                string key = profile.CampaignClears[i];
                if (string.IsNullOrEmpty(key) || !key.StartsWith(prefix, System.StringComparison.Ordinal))
                    continue;
                if (int.TryParse(key.Substring(prefix.Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out int wave)
                    && CampaignPlan.GrantsStar(routeId, wave))
                    count++;
            }

            return count > 10 ? 10 : count;
        }

        static Sprite _star;

        static Sprite StarSprite()
        {
            if (_star != null)
                return _star;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];
            Vector2[] poly = StarPolygon();
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size;
                    float v = (y + 0.5f) / size;
                    pixels[y * size + x] = PointInPolygon(poly, u, v)
                        ? new Color32(255, 255, 255, 255)
                        : new Color32(0, 0, 0, 0);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            _star = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
            _star.hideFlags = HideFlags.HideAndDontSave;
            return _star;
        }

        static Vector2[] StarPolygon()
        {
            var points = new Vector2[10];
            for (int i = 0; i < points.Length; i++)
            {
                float angle = (Mathf.PI * 0.5f) - (i * Mathf.PI / 5f);
                float radius = (i % 2 == 0) ? 0.46f : 0.19f;
                points[i] = new Vector2(0.5f + Mathf.Cos(angle) * radius, 0.5f + Mathf.Sin(angle) * radius);
            }

            return points;
        }

        static bool PointInPolygon(Vector2[] poly, float x, float y)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                if (((poly[i].y > y) != (poly[j].y > y))
                    && (x < (poly[j].x - poly[i].x) * (y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x))
                    inside = !inside;
            }

            return inside;
        }

        public static void Company(CatalogDocument catalog, TMP_Text status)
        {
            Close();
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            Transform parent = canvas != null ? canvas.transform : null;
            RectTransform root = UiFactory.Full("MenuOverlay", parent);
            TMP_FontAsset font = UiFactory.FindFont();
            ProfileState profile = ProfileService.Profile;
            Transform list = Side("CompanyList", root, 0f, 0.76f);
            Transform detail = Side("CompanyDetail", root, 0.76f, 1f);
            PlaceTitle(list, font, Loc.Get("ui.company.title"));
            if (profile == null)
            {
                UiFactory.Label("CompanyEmpty", detail, font, Loc.Get("ui.menu.corrupt"));
                UiFactory.Button("CompanyBack", detail, font, Loc.Get("ui.common.back"), Close);
                return;
            }

            Transform grid = CharacterGrid(list);
            bool knownHero = false;
            if (profile.Heroes != null)
            {
                for (int i = 0; i < profile.Heroes.Count; i++)
                {
                    RecruitedHero hero = profile.Heroes[i];
                    string heroId = hero.Id;
                    if (_companySelection == "hero:" + heroId)
                        knownHero = true;
                    string caption = HeroName(hero) + "\n"
                        + string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.company.level"), hero.Level) + "\n"
                        + ClassLabel(hero);
                    UiFactory.Card("CompanyHero_" + hero.Id, grid, font, caption, ArtBindings.Character(hero.RaceId, hero.Level, hero.ClassId, hero.SpecializationId), () =>
                    {
                        _companySelection = "hero:" + heroId;
                        Company(catalog, status);
                    });
                }
            }

            if (profile.Heroes == null || profile.Heroes.Count == 0)
            {
                _companySelection = string.Empty;
                UiFactory.Label("CompanyEmpty", grid, font, Loc.Get("ui.company.empty"));
            }
            else if (!knownHero)
                _companySelection = "hero:" + profile.Heroes[0].Id;

            CompanyDetail(detail, font, catalog, status, profile);
            FormationBook.Ensure(profile);
            for (int formation = 0; formation < FormationBook.Count; formation++)
            {
                int index = formation;
                UiFactory.Button("FormationSave_" + index, detail, font, Loc.Get("ui.company.formation") + " " + (index + 1), () =>
                {
                    GameLaunch.LaunchPlace[] places = GameLaunch.Places;
                    if (places == null || places.Length == 0)
                        return;
                    var seats = new List<SavedSeat>();
                    for (int p = 0; p < places.Length; p++)
                        seats.Add(new SavedSeat { SlotId = places[p].SlotId, Token = places[p].Token });
                    FormationBook.Save(profile, index, seats);
                    ProfileService.Save();
                });
            }

            if (!profile.TutorialSkipped && profile.TutorialStep < 1)
            {
                UiFactory.Button("TutorialSkip", detail, font, Loc.Get("ui.tutorial.skip"), () =>
                {
                    profile.TutorialSkipped = true;
                    profile.TutorialStep = 1;
                    ProfileService.Save();
                    Company(catalog, status);
                });
            }

            UiFactory.Button("CompanyBack", detail, font, Loc.Get("ui.common.back"), Close);
        }

        static void PlaceTitle(Transform parent, TMP_FontAsset font, string value)
        {
            Object.DestroyImmediate(parent.GetComponent<VerticalLayoutGroup>());
            var title = new GameObject("CompanyTitle", typeof(RectTransform));
            title.transform.SetParent(parent, false);
            var rect = title.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(0f, 64f);
            rect.anchoredPosition = new Vector2(0f, -8f);
            var text = title.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = value;
            text.fontSize = 32f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = UiFactory.Ink;
            text.raycastTarget = false;
        }

        static Transform CharacterGrid(Transform side)
        {
            var host = new GameObject("CompanyScroll", typeof(RectTransform));
            host.transform.SetParent(side, false);
            var hostRect = host.GetComponent<RectTransform>();
            hostRect.anchorMin = Vector2.zero;
            hostRect.anchorMax = Vector2.one;
            hostRect.offsetMin = new Vector2(8f, 8f);
            hostRect.offsetMax = new Vector2(-8f, -76f);
            var viewport = new GameObject("Viewport", typeof(RectTransform));
            viewport.transform.SetParent(host.transform, false);
            var viewRect = viewport.GetComponent<RectTransform>();
            viewRect.anchorMin = Vector2.zero;
            viewRect.anchorMax = Vector2.one;
            viewRect.offsetMin = Vector2.zero;
            viewRect.offsetMax = Vector2.zero;
            viewport.AddComponent<RectMask2D>();
            viewport.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f);
            var scroll = host.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.viewport = viewRect;
            var content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(viewport.transform, false);
            var contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            var grid = content.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.cellSize = new Vector2(640f, 148f);
            grid.spacing = new Vector2(16f, 12f);
            grid.childAlignment = TextAnchor.UpperCenter;
            var fitter = content.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = contentRect;
            return content.transform;
        }

        static void CompanyDetail(Transform detail, TMP_FontAsset font, CatalogDocument catalog, TMP_Text status, ProfileState profile)
        {
            if (_companySelection.StartsWith("hero:", System.StringComparison.Ordinal))
            {
                RecruitedHero hero = TavernBook.FindHero(profile, _companySelection.Substring(5));
                if (hero == null)
                    return;
                string text = HeroName(hero) + "\n"
                    + string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.company.level"), hero.Level) + "\n"
                    + RaceLabel(hero.RaceId) + "\n"
                    + ClassLabel(hero) + "\n"
                    + string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.guild.power"), TavernBook.PhysicalOf(profile, hero) + TavernBook.MagicOf(profile, hero)) + "\n"
                    + "F " + TavernBook.PhysicalOf(profile, hero).ToString(CultureInfo.InvariantCulture)
                    + " · M " + TavernBook.MagicOf(profile, hero).ToString(CultureInfo.InvariantCulture)
                    + " · " + TavernRules.Quality(hero.RaceId, hero.PhysicalBase, hero.PhysicalGrowth, hero.MagicBase, hero.MagicGrowth) + "\n"
                    + ProjectionLine(profile, hero) + "\n"
                    + GearLabel(profile, hero) + "\n"
                    + hero.CooldownSeconds.ToString("0.##", CultureInfo.InvariantCulture) + " s · "
                    + hero.RangeTiles.ToString("0.#", CultureInfo.InvariantCulture);
                TMP_Text label = UiFactory.Label("CompanyDetailBody", detail, font, text);
                label.fontSize = 22f;
                LayoutElement body = label.GetComponent<LayoutElement>();
                body.minHeight = 210f;
                body.preferredHeight = 248f;
                ArtBindings.Stamp(label, ArtBindings.Character(hero.RaceId, hero.Level, hero.ClassId, hero.SpecializationId), 72f);
                Transform gear = GearScroll(detail);
                label.transform.SetParent(gear, false);
                UiFactory.Label("CompanyRole", gear, font, Loc.Get("ui.company.role"));
                CompanyGear(gear, font, catalog, status, profile, hero);
                return;
            }

            string unitId = _companySelection.StartsWith("unit:", System.StringComparison.Ordinal) ? _companySelection.Substring(5) : _companySelection;
            UnitDefinition unit = null;
            for (int i = 0; i < catalog.Units.Count; i++)
            {
                if (catalog.Units[i].Id == unitId)
                    unit = catalog.Units[i];
            }

            if (unit == null)
                return;
            bool unlocked = CampaignBook.UnitUnlocked(unit.UnlockAfterRoute, profile.CompletedRoutes);
            bool member = profile.Roster.Contains(unit.Id);
            int rank = CampaignBook.RankOf(profile, unit.Id);
            string lane = unit.TargetsAir ? Loc.Get("ui.codex.air") : Loc.Get("ui.codex.ground");
            string sheet = unit.Name + "\n"
                + string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.company.level"), rank) + "\n"
                + unit.ClassName + " · " + unit.Race + "\n"
                + lane + "\n"
                + unit.Damage.ToString("0.##", CultureInfo.InvariantCulture) + " · "
                + unit.RangeTiles.ToString("0.#", CultureInfo.InvariantCulture) + "\n"
                + (member ? Loc.Get("ui.company.in") : Loc.Get("ui.company.out"));
            TMP_Text sheetLabel = UiFactory.Label("CompanyDetailBody", detail, font, sheet);
            sheetLabel.fontSize = 22f;
            LayoutElement sheetBody = sheetLabel.GetComponent<LayoutElement>();
            sheetBody.minHeight = 168f;
            sheetBody.preferredHeight = 196f;
            ArtBindings.Stamp(sheetLabel, PortraitOf(unit), 72f);
            string id = unit.Id;
            UiFactory.Button("CompanyToggle", detail, font, member ? Loc.Get("ui.company.out") : Loc.Get("ui.company.in"), () =>
            {
                if (!CampaignBook.TryToggleRoster(profile, catalog, id, 6) && status != null)
                    status.text = Loc.Get(unlocked ? "ui.company.full" : "ui.company.locked");
                else
                    ProfileService.Save();
                Company(catalog, status);
            });
        }

        static void CompanyGear(Transform parent, TMP_FontAsset font, CatalogDocument catalog, TMP_Text status, ProfileState profile, RecruitedHero hero)
        {
            string heroId = hero.Id;
            UiFactory.Label("CompanyGearTitle", parent, font, Loc.Get("ui.company.equip_title"));
            GearSlot(parent, font, catalog, status, profile, hero, "weapon", hero.WeaponId, "ui.company.slot_weapon");
            GearSlot(parent, font, catalog, status, profile, hero, "armor", hero.ArmorId, "ui.company.slot_armor");
            GearSlot(parent, font, catalog, status, profile, hero, "accessory", hero.AccessoryId, "ui.company.slot_accessory");
            UiFactory.Label("CompanyBagTitle", parent, font, Loc.Get("ui.company.bag"));
            int shown = 0;
            if (profile.Items != null)
            {
                for (int i = 0; i < profile.Items.Count; i++)
                {
                    OwnedItem item = profile.Items[i];
                    if (item == null)
                        continue;
                    if (item.Id == hero.WeaponId || item.Id == hero.ArmorId || item.Id == hero.AccessoryId)
                        continue;
                    string itemId = item.Id;
                    string name = ItemLabel(item.OfferId);
                    UiFactory.Button("CompanyEquip_" + heroId + "_" + itemId, parent, font, EquipCaption(profile, hero, item, name), () =>
                    {
                        if (TavernBook.TryEquip(profile, heroId, itemId))
                            ProfileService.Save();
                        Company(catalog, status);
                    });
                    shown++;
                }
            }

            if (shown == 0)
                UiFactory.Label("CompanyBagEmpty", parent, font, Loc.Get("ui.company.bag_empty"));
        }

        static void GearSlot(Transform parent, TMP_FontAsset font, CatalogDocument catalog, TMP_Text status, ProfileState profile, RecruitedHero hero, string slot, string itemId, string labelKey)
        {
            string worn = string.IsNullOrEmpty(itemId) ? Loc.Get("ui.tavern.none") : ItemNameOf(profile, itemId);
            string caption = string.Format(CultureInfo.InvariantCulture, Loc.Get(labelKey), worn);
            if (string.IsNullOrEmpty(itemId))
            {
                UiFactory.Label("CompanySlot_" + slot, parent, font, caption);
                return;
            }

            string heroId = hero.Id;
            UiFactory.Button("CompanyClear_" + slot + "_" + heroId, parent, font, string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.company.clear_slot"), caption), () =>
            {
                if (TavernBook.TryUnequipSlot(profile, heroId, slot))
                    ProfileService.Save();
                Company(catalog, status);
            });
        }

        static Transform GearScroll(Transform detail)
        {
            var host = new GameObject("CompanyGearScroll", typeof(RectTransform));
            host.transform.SetParent(detail, false);
            var hostRect = host.GetComponent<RectTransform>();
            var space = host.AddComponent<LayoutElement>();
            space.flexibleHeight = 1f;
            space.minHeight = 360f;
            host.AddComponent<RectMask2D>();
            host.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f);
            var scroll = host.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.viewport = hostRect;
            var content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(host.transform, false);
            var contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            var layout = content.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.padding = new RectOffset(4, 4, 4, 4);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = content.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = contentRect;
            return content.transform;
        }

        static Transform Side(string name, Transform parent, float min, float max)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(min, 0f);
            rect.anchorMax = new Vector2(max, 1f);
            rect.offsetMin = new Vector2(16f, 16f);
            rect.offsetMax = new Vector2(-16f, -16f);
            var image = go.AddComponent<Image>();
            image.color = new Color(0.07f, 0.06f, 0.05f, 0.92f);
            ArtSkin.Panel(image);
            var layout = go.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 16, 16);
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return go.transform;
        }

        public static void Codex(CatalogDocument catalog)
        {
            Transform column = Open();
            TMP_FontAsset font = UiFactory.FindFont();
            UiFactory.Label("CodexTitle", column, font, Loc.Get("ui.codex.title"));
            ProfileState profile = ProfileService.Profile;
            int completed = profile == null ? 0 : profile.CompletedRoutes;
            for (int i = 0; i < catalog.Units.Count; i++)
            {
                UnitDefinition unit = catalog.Units[i];
                bool unlocked = CampaignBook.UnitUnlocked(unit.UnlockAfterRoute, completed);
                string air = unit.TargetsAir ? Loc.Get("ui.codex.air") : Loc.Get("ui.codex.ground");
                string caption = unit.Name + "\n" + air + "  " + unit.Damage.ToString("0.##", CultureInfo.InvariantCulture)
                    + "  " + unit.RangeTiles.ToString("0.#", CultureInfo.InvariantCulture)
                    + (unlocked ? string.Empty : "  " + Loc.Get("ui.company.locked"));
                UiFactory.Label("Codex_" + unit.Id, column, font, caption);
            }

            List<EnemyDefinition> foes = CampaignPlan.IsLoaded ? CampaignPlan.Enemies() : catalog.Enemies;
            for (int i = 0; i < foes.Count; i++)
            {
                EnemyDefinition enemy = foes[i];
                string special = enemy.Traits != null && enemy.Traits.Count > 0 ? enemy.Traits[0].Kind : string.Empty;
                string caption = enemy.Name + "\n" + enemy.Hp.ToString("0", CultureInfo.InvariantCulture)
                    + (enemy.Air ? "  " + Loc.Get("ui.codex.air") : string.Empty)
                    + (enemy.Boss ? "  " + Loc.Get("ui.codex.boss") : enemy.Elite ? "  " + Loc.Get("ui.codex.elite") : string.Empty)
                    + (string.IsNullOrEmpty(special) ? string.Empty : "  " + special);
                UiFactory.Label("CodexEnemy_" + enemy.Id, column, font, caption);
            }

            UiFactory.Button("CodexBack", column, font, Loc.Get("ui.common.back"), Close);
        }

        static string RepeatCaption(ProfileState profile)
        {
            int mode = profile == null ? 0 : profile.AutoRepeat;
            if (mode < 0 || mode > 2)
                mode = 0;
            return Loc.Get("ui.settings.repeat") + ": " + Loc.Get("ui.settings.repeat." + mode.ToString(CultureInfo.InvariantCulture));
        }

        public static void Settings(CatalogDocument catalog, TMP_Text status)
        {
            Transform column = Open();
            TMP_FontAsset font = UiFactory.FindFont();
            ProfileState profile = ProfileService.Profile;
            UiFactory.Label("SettingsTitle", column, font, Loc.Get("ui.settings.title"));
            if (profile == null)
            {
                UiFactory.Button("SettingsBack", column, font, Loc.Get("ui.common.back"), Close);
                return;
            }

            ProfileSettings settings = profile.Settings;
            UiFactory.Button("LocaleButton", column, font, Loc.Get("ui.settings.locale") + " " + settings.Locale, () =>
            {
                settings.Locale = settings.Locale == Loc.English ? Loc.Spanish : Loc.English;
                ProfileService.Save();
                Settings(catalog, status);
            });
            Step(column, font, "Master", Loc.Get("ui.settings.master"), settings.Master, value => settings.Master = value, catalog, status);
            Step(column, font, "Music", Loc.Get("ui.settings.music"), settings.Music, value => settings.Music = value, catalog, status);
            Step(column, font, "Sfx", Loc.Get("ui.settings.sfx"), settings.Sfx, value => settings.Sfx = value, catalog, status);
            UiFactory.Button("TextScaleButton", column, font, Loc.Get("ui.settings.text") + " " + settings.TextScale.ToString("0.0", CultureInfo.InvariantCulture), () =>
            {
                settings.TextScale = settings.TextScale >= 1.6d ? 0.8d : settings.TextScale + 0.2d;
                ProfileService.Save();
                Settings(catalog, status);
            });
            UiFactory.Button("VfxButton", column, font, Loc.Get("ui.settings.vfx") + " " + (settings.ReduceVfx ? Loc.Get("ui.settings.on") : Loc.Get("ui.settings.off")), () =>
            {
                settings.ReduceVfx = !settings.ReduceVfx;
                ProfileService.Save();
                Settings(catalog, status);
            });
            UiFactory.Button("VibrationButton", column, font, Loc.Get("ui.settings.vibration") + " " + (settings.Vibration ? Loc.Get("ui.settings.on") : Loc.Get("ui.settings.off")), () =>
            {
                settings.Vibration = !settings.Vibration;
                ProfileService.Save();
                Settings(catalog, status);
            });
            UiFactory.Button("QualityButton", column, font, Loc.Get("ui.settings.quality") + " " + settings.Quality.ToString(CultureInfo.InvariantCulture), () =>
            {
                settings.Quality = (settings.Quality + 1) % 3;
                ProfileService.Save();
                Settings(catalog, status);
            });
            UiFactory.Button("SettingsRepeat", column, font, RepeatCaption(profile), () =>
            {
                profile.AutoRepeat = (profile.AutoRepeat + 1) % 3;
                ProfileService.Save();
                Settings(catalog, status);
            });
            UiFactory.Button("FarmDefeats", column, font, Loc.Get("ui.farm.defeats") + " " + profile.FarmStopDefeats.ToString(CultureInfo.InvariantCulture), () =>
            {
                profile.FarmStopDefeats = (profile.FarmStopDefeats + 1) % 4;
                ProfileService.Save();
                Settings(catalog, status);
            });
            int[] goldStops = { 0, 500, 2000, 5000 };
            UiFactory.Button("FarmGold", column, font, Loc.Get("ui.farm.gold") + " " + profile.FarmStopGold.ToString(CultureInfo.InvariantCulture), () =>
            {
                int next = 0;
                for (int g = 0; g < goldStops.Length; g++)
                {
                    if (goldStops[g] == profile.FarmStopGold)
                        next = goldStops[(g + 1) % goldStops.Length];
                }

                profile.FarmStopGold = next;
                ProfileService.Save();
                Settings(catalog, status);
            });
            int[] timeStops = { 0, 300, 900 };
            UiFactory.Button("FarmTime", column, font, Loc.Get("ui.farm.time") + " " + profile.FarmStopSeconds.ToString(CultureInfo.InvariantCulture), () =>
            {
                int next = 0;
                for (int t = 0; t < timeStops.Length; t++)
                {
                    if (timeStops[t] == profile.FarmStopSeconds)
                        next = timeStops[(t + 1) % timeStops.Length];
                }

                profile.FarmStopSeconds = next;
                ProfileService.Save();
                Settings(catalog, status);
            });
            UiFactory.Button("HistoryButton", column, font, Loc.Get("ui.history.title"), () => History(catalog, status));
            UiFactory.Button("ResetButton", column, font, Loc.Get("ui.settings.reset"), () => ConfirmReset(catalog, status));
            UiFactory.Button("SettingsBack", column, font, Loc.Get("ui.common.back"), Close);
        }

        static void ConfirmReset(CatalogDocument catalog, TMP_Text status)
        {
            Transform column = Open();
            TMP_FontAsset font = UiFactory.FindFont();
            UiFactory.Label("ResetTitle", column, font, Loc.Get("ui.settings.reset_confirm"));
            UiFactory.Button("ResetContinue", column, font, Loc.Get("ui.settings.reset_continue"), () => ConfirmResetFinal(catalog, status));
            UiFactory.Button("ResetCancel", column, font, Loc.Get("ui.common.cancel"), () => Settings(catalog, status));
        }

        static void ConfirmResetFinal(CatalogDocument catalog, TMP_Text status)
        {
            Transform column = Open();
            TMP_FontAsset font = UiFactory.FindFont();
            UiFactory.Label("ResetFinalTitle", column, font, Loc.Get("ui.settings.reset_final"));
            UiFactory.Button("ResetConfirm", column, font, Loc.Get("ui.settings.reset_do"), () =>
            {
                if (ProfileService.ConfirmNew(catalog) && status != null)
                    status.text = Loc.Get("ui.menu.created");
                Close();
            });
            UiFactory.Button("ResetCancel", column, font, Loc.Get("ui.common.cancel"), () => Settings(catalog, status));
        }

        static void Step(Transform column, TMP_FontAsset font, string id, string caption, double current, System.Action<double> assign, CatalogDocument catalog, TMP_Text status)
        {
            UiFactory.Button(id + "Down", column, font, caption + " " + current.ToString("0.0", CultureInfo.InvariantCulture) + " −", () =>
            {
                assign(current <= 0.05d ? 1d : current - 0.1d);
                ProfileService.Save();
                Settings(catalog, status);
            });
        }

        static Transform Pair(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var layout = go.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            var element = go.AddComponent<LayoutElement>();
            float height = Mathf.Max(140f, UiMetrics.ButtonHeight);
            element.minHeight = height;
            element.preferredHeight = height;
            return go.transform;
        }

        static Sprite PortraitOf(UnitDefinition unit)
        {
            if (unit == null || string.IsNullOrEmpty(unit.Portrait))
                return null;
            var art = Resources.Load<UmbralAssetCatalog>("Umbral/UmbralAssetCatalog");
            if (art == null)
                return null;
            Sprite character = art.FindSprite("portraits", unit.Id + "_character");
            if (character != null)
                return character;
            string id = unit.Portrait;
            int dot = id.LastIndexOf('.');
            if (dot > 0)
                id = id.Substring(0, dot);
            return art.FindSprite("portraits", id);
        }

        static void StartRoute(CatalogDocument catalog, string routeId, int routeIndex, bool open, TMP_Text status)
        {
            if (!open)
            {
                if (status != null)
                    status.text = Loc.Get("ui.campaign.locked");
                return;
            }

            if (!ProfileService.EnsureCreated(catalog))
                return;
            GameLaunch.Prepare(ProfileService.Profile, routeId);
            SceneManager.LoadScene("Battle");
        }

        static void TapOro(ProfileState profile, CatalogDocument catalog, TMP_Text status, bool force)
        {
            if (profile == null || profile.GoblinGift)
                return;
            ArtAudio.Click();
            _oroTaps++;
            if (_oroTaps < 10)
                return;
            _oroTaps = 0;
            if (!TavernBook.TryGiftGoblin(profile))
                return;
            ProfileService.Save();
            RecruitedHero last = profile.Heroes[profile.Heroes.Count - 1];
            if (status != null)
                status.text = Loc.Get("ui.easter.goblin");
            Tavern(catalog, status, force && !TavernBook.HasAttacker(profile));
            TavernMoments.Reveal(last, profile);
        }

        public static void ShowBriefing(CatalogDocument catalog, TMP_Text status)
        {
            Close();
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            Transform parent = canvas != null ? canvas.transform : null;
            RectTransform root = UiFactory.Full("MenuOverlay", parent);
            Transform column = UiFactory.Column(root);
            TMP_FontAsset font = UiFactory.FindFont();
            TMP_Text heading = UiFactory.Label("BriefingTitle", column, font, Loc.Get("ui.briefing.title"));
            heading.fontSize = 54f;
            heading.enableAutoSizing = false;
            LayoutElement headingLayout = heading.GetComponent<LayoutElement>();
            headingLayout.minHeight = 88f;
            headingLayout.preferredHeight = 88f;
            TMP_Text body = UiFactory.Label("BriefingBody", column, font, Loc.Get("ui.briefing.body"));
            body.fontSize = 28f;
            body.enableAutoSizing = false;
            body.alignment = TextAlignmentOptions.Top;
            LayoutElement bodyLayout = body.GetComponent<LayoutElement>();
            bodyLayout.minHeight = 460f;
            bodyLayout.preferredHeight = 520f;
            ProfileState profile = ProfileService.Profile;
            bool needsRecruit = !TavernBook.HasAttacker(profile);
            UiFactory.Button("BriefingConfirm", column, font, Loc.Get(needsRecruit ? "ui.briefing.confirm" : "ui.common.confirm"), () =>
            {
                if (profile != null)
                {
                    profile.BriefingSeen = true;
                    if (!TavernBook.HasAttacker(profile))
                        TavernBook.GrantRecruitGold(profile);
                    ProfileService.Save();
                }

                if (profile != null && !TavernBook.HasAttacker(profile))
                    Tavern(catalog, status, true);
                else
                    Close();
            });
        }

        public static void Tavern(CatalogDocument catalog, TMP_Text status)
        {
            Tavern(catalog, status, false);
        }

        public static void Tavern(CatalogDocument catalog, TMP_Text status, bool forceRecruit)
        {
            if (forceRecruit)
                _classHeroId = string.Empty;
            if (!string.IsNullOrEmpty(_classHeroId))
            {
                ShowClasses(catalog, status);
                return;
            }

            Close();
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            Transform parent = canvas != null ? canvas.transform : null;
            RectTransform root = UiFactory.Full("MenuOverlay", parent);
            TMP_FontAsset font = UiFactory.FindFont();
            ProfileState profile = ProfileService.Profile;
            bool force = forceRecruit && profile != null && !TavernBook.HasAttacker(profile);
            if (force)
            {
                TavernBook.GrantRecruitGold(profile);
                ProfileService.Save();
            }

            var header = new GameObject("TavernHeader", typeof(RectTransform));
            header.transform.SetParent(root, false);
            var headerRect = header.GetComponent<RectTransform>();
            headerRect.anchorMin = new Vector2(0f, 1f);
            headerRect.anchorMax = new Vector2(1f, 1f);
            headerRect.pivot = new Vector2(0.5f, 1f);
            headerRect.sizeDelta = new Vector2(0f, 128f);
            var headerLayout = header.AddComponent<HorizontalLayoutGroup>();
            headerLayout.padding = new RectOffset(28, 28, 12, 8);
            headerLayout.spacing = 24f;
            headerLayout.childAlignment = TextAnchor.MiddleCenter;
            headerLayout.childControlWidth = true;
            headerLayout.childControlHeight = true;
            headerLayout.childForceExpandWidth = false;
            headerLayout.childForceExpandHeight = true;
            if (!force)
            {
            Button tavernBack = UiFactory.Button("TavernBack", header.transform, font, Loc.Get("ui.common.back"), () =>
            {
                _classHeroId = string.Empty;
                Close();
            });
            LayoutElement tavernBackLayout = tavernBack.GetComponent<LayoutElement>();
            tavernBackLayout.flexibleWidth = 0f;
            tavernBackLayout.preferredWidth = 280f;
            }
            TMP_Text tavernTitle = UiFactory.Label("TavernTitle", header.transform, font, Loc.Get("ui.tavern.title"));
            tavernTitle.GetComponent<LayoutElement>().flexibleWidth = 1f;
            int purse = profile == null ? 0 : profile.Purse;
            TMP_Text purseLabel = UiFactory.Label("TavernPurse", header.transform, font, string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.tavern.purse"), purse));
            purseLabel.GetComponent<LayoutElement>().flexibleWidth = 1f;
            purseLabel.fontSize = 42f;
            purseLabel.enableAutoSizing = false;
            purseLabel.color = new Color(0.95f, 0.78f, 0.28f, 1f);
            purseLabel.raycastTarget = true;
            var oro = purseLabel.gameObject.AddComponent<Button>();
            oro.transition = Selectable.Transition.None;
            oro.targetGraphic = purseLabel;
            oro.onClick.AddListener(() => TapOro(profile, catalog, status, force));
            var body = new GameObject("TavernBody", typeof(RectTransform));
            body.transform.SetParent(root, false);
            var bodyRect = body.GetComponent<RectTransform>();
            bodyRect.anchorMin = Vector2.zero;
            bodyRect.anchorMax = Vector2.one;
            bodyRect.offsetMax = new Vector2(0f, -128f);
            Transform column = UiFactory.Column(bodyRect);
            if (force)
                UiFactory.Label("TavernNeed", column, font, Loc.Get("ui.briefing.need"));
            int cost = profile == null ? TavernRules.FirstCharacterCost : TavernRules.CharacterCost(profile.PurchaseCount);
            UiFactory.Button("TavernRecruit", column, font, string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.tavern.recruit"), cost), () =>
            {
                if (profile == null || !TavernBook.TryRecruitHero(profile))
                {
                    if (status != null)
                        status.text = Loc.Get("ui.tavern.poor");
                    Tavern(catalog, status, force);
                    return;
                }

                ProfileService.Save();
                RecruitedHero last = profile.Heroes[profile.Heroes.Count - 1];
                if (status != null)
                    status.text = string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.tavern.recruited"), Loc.Get("ui.race." + last.RaceId));
                bool stillForced = force && !TavernBook.CanAttack(profile, last);
                Tavern(catalog, status, stillForced);
                TavernMoments.Reveal(last, profile);
            });
            if (!force && profile != null && profile.Stars >= V11Rules.DirectedStars)
            {
                int directed = V1Math.DirectedRecruitCost(cost);
                for (int i = 0; i < TavernRules.Races.Length; i++)
                {
                    string raceId = TavernRules.Races[i];
                    UiFactory.Button("TavernDirected_" + raceId, column, font, string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.tavern.directed"), Loc.Get("ui.race." + raceId), directed), () =>
                    {
                        if (!TavernBook.TryRecruitDirected(profile, raceId))
                        {
                            if (status != null)
                                status.text = Loc.Get("ui.tavern.poor");
                        }
                        else
                        {
                            ProfileService.Save();
                            RecruitedHero last = profile.Heroes[profile.Heroes.Count - 1];
                            if (status != null)
                                status.text = string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.tavern.recruited"), Loc.Get("ui.race." + last.RaceId));
                            Tavern(catalog, status);
                            TavernMoments.Reveal(last, profile);
                            return;
                        }

                        Tavern(catalog, status);
                    });
                }
            }

            if (!force)
            {
                Shop(column, font, catalog, status, profile);
                UiFactory.Label("TavernGuildHint", column, font, Loc.Get("ui.guild.heroes"));
            }
        }

        static void HeroCard(Transform column, TMP_FontAsset font, CatalogDocument catalog, TMP_Text status, ProfileState profile, RecruitedHero hero)
        {
            string className = ClassLabel(hero);
            string caption = string.Format(
                CultureInfo.InvariantCulture,
                Loc.Get("ui.tavern.hero"),
                RaceLabel(hero.RaceId),
                hero.Level,
                TavernBook.PhysicalOf(profile, hero),
                TavernBook.MagicOf(profile, hero),
                className,
                GearLabel(profile, hero));
            caption += "\n" + hero.CooldownSeconds.ToString("0.##", CultureInfo.InvariantCulture)
                + " s · " + hero.RangeTiles.ToString("0.#", CultureInfo.InvariantCulture);
            TMP_Text heroLabel = UiFactory.Label("TavernHero_" + hero.Id, column, font, caption);
            ArtBindings.Stamp(heroLabel, ArtBindings.Character(hero.RaceId, hero.Level, hero.ClassId, hero.SpecializationId), 96f);
            LayoutElement heroLayout = heroLabel.GetComponent<LayoutElement>();
            heroLayout.minHeight = 168f;
            heroLayout.preferredHeight = 168f;
            string heroId = hero.Id;
            int trainCost = V1Math.TrainingCost(hero.Level);
            if (hero.Level == V1Math.ClassLevel - 1)
            {
                UiFactory.Button("TavernTrain_" + heroId, column, font, string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.tavern.train_class"), trainCost), () =>
                {
                    _classHeroId = heroId;
                    _trainingGate = true;
                    _pickingSpec = false;
                    Tavern(catalog, status);
                });
            }
            else if (hero.Level == V1Math.SpecializationLevel - 1 && !string.IsNullOrEmpty(hero.ClassId))
            {
                UiFactory.Button("TavernTrain_" + heroId, column, font, string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.tavern.train_spec"), trainCost), () =>
                {
                    _classHeroId = heroId;
                    _trainingGate = true;
                    _pickingSpec = true;
                    Tavern(catalog, status);
                });
            }
            else if (hero.Level < V1Math.LevelCap)
            {
                UiFactory.Button("TavernTrain_" + heroId, column, font, string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.tavern.train"), hero.Level + 1, trainCost), () =>
                {
                    if (TavernBook.TryTrain(profile, heroId, string.Empty))
                        ProfileService.Save();
                    else if (status != null)
                        status.text = Loc.Get("ui.tavern.poor");
                    Tavern(catalog, status);
                });
                TrainBatch(column, font, catalog, status, profile, heroId, 5);
                TrainBatch(column, font, catalog, status, profile, heroId, 10);
                UiFactory.Button("TavernTrainMax_" + heroId, column, font, Loc.Get("ui.tavern.train_max"), () =>
                {
                    if (TavernBook.TryTrainBatch(profile, heroId, 100) > 0)
                        ProfileService.Save();
                    Tavern(catalog, status);
                });
            }

            if (TavernRules.CanChooseClass(hero.Level, hero.ClassId))
            {
                UiFactory.Button("TavernClass_" + heroId, column, font, Loc.Get("ui.tavern.choose"), () =>
                {
                    _classHeroId = heroId;
                    _trainingGate = false;
                    _pickingSpec = false;
                    Tavern(catalog, status);
                });
            }

            if (hero.Level >= V1Math.SpecializationLevel && !string.IsNullOrEmpty(hero.ClassId) && string.IsNullOrEmpty(hero.SpecializationId))
            {
                UiFactory.Button("TavernSpec_" + heroId, column, font, Loc.Get("ui.tavern.spec"), () =>
                {
                    _classHeroId = heroId;
                    _trainingGate = false;
                    _pickingSpec = true;
                    Tavern(catalog, status);
                });
            }

            for (int n = 0; n < profile.Items.Count; n++)
            {
                OwnedItem item = profile.Items[n];
                if (item.Id == hero.WeaponId || item.Id == hero.ArmorId || item.Id == hero.AccessoryId || item.Id == hero.ItemId)
                    continue;
                string itemId = item.Id;
                UiFactory.Button("TavernEquip_" + heroId + "_" + itemId, column, font, EquipCaption(profile, hero, item, ItemLabel(item.OfferId)), () =>
                {
                    if (TavernBook.TryEquip(profile, heroId, itemId))
                        ProfileService.Save();
                    Tavern(catalog, status);
                });
            }

            if (!string.IsNullOrEmpty(hero.WeaponId) || !string.IsNullOrEmpty(hero.ArmorId) || !string.IsNullOrEmpty(hero.AccessoryId) || !string.IsNullOrEmpty(hero.ItemId))
            {
                UiFactory.Button("TavernUnequip_" + heroId, column, font, Loc.Get("ui.tavern.unequip"), () =>
                {
                    if (TavernBook.TryUnequip(profile, heroId))
                        ProfileService.Save();
                    Tavern(catalog, status);
                });
            }
        }

        static void Shop(Transform column, TMP_FontAsset font, CatalogDocument catalog, TMP_Text status, ProfileState profile)
        {
            Transform tabs = Pair("TavernTabs", column);
            TintTab(UiFactory.Button("TavernShop_weapon", tabs, font, Loc.Get("ui.tavern.shop_weapon"), () =>
            {
                _shopSlot = "weapon";
                Tavern(catalog, status);
            }), "weapon");
            TintTab(UiFactory.Button("TavernShop_armor", tabs, font, Loc.Get("ui.tavern.shop_armor"), () =>
            {
                _shopSlot = "armor";
                Tavern(catalog, status);
            }), "armor");
            TintTab(UiFactory.Button("TavernShop_accessory", tabs, font, Loc.Get("ui.tavern.shop_accessory"), () =>
            {
                _shopSlot = "accessory";
                Tavern(catalog, status);
            }), "accessory");
            Transform grid = ItemGrid(column);
            if (!V1Content.IsLoaded)
            {
                for (int i = 0; i < TavernRules.Items.Length; i++)
                    ShopButton(grid, font, catalog, status, profile, TavernRules.Items[i].Id, TavernRules.Items[i].Cost, Loc.Get("ui.tavern.item_name." + TavernRules.Items[i].Id), string.Empty);
                SizeGrid(grid, TavernRules.Items.Length);
                return;
            }

            var offers = new List<ItemCard>();
            V1Content.CopySlot(_shopSlot, offers);
            for (int i = 0; i < offers.Count; i++)
                ShopButton(grid, font, catalog, status, profile, offers[i].Id, offers[i].Price, offers[i].Name, ItemEffect(offers[i]));
            SizeGrid(grid, offers.Count);
        }

        static void TintTab(Button button, string slot)
        {
            Color tint = slot == "weapon"
                ? new Color(0.72f, 0.48f, 0.22f, 1f)
                : slot == "armor"
                    ? new Color(0.45f, 0.58f, 0.78f, 1f)
                    : new Color(0.62f, 0.42f, 0.72f, 1f);
            bool selected = _shopSlot == slot;
            if (!selected)
                tint *= 0.55f;
            var colors = button.colors;
            colors.normalColor = tint;
            colors.highlightedColor = tint * 1.15f;
            colors.pressedColor = tint * 0.8f;
            colors.selectedColor = colors.highlightedColor;
            button.colors = colors;
            Image image = button.targetGraphic as Image;
            if (image != null)
                image.color = Color.white;
        }

        static Transform ItemGrid(Transform parent)
        {
            var go = new GameObject("TavernGrid", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var grid = go.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.spacing = new Vector2(12f, 12f);
            grid.cellSize = new Vector2(380f, 220f);
            grid.childAlignment = TextAnchor.UpperCenter;
            var layout = go.AddComponent<LayoutElement>();
            layout.minHeight = 232f;
            layout.preferredHeight = 232f;
            layout.flexibleWidth = 1f;
            return go.transform;
        }

        static void SizeGrid(Transform grid, int count)
        {
            LayoutElement layout = grid.GetComponent<LayoutElement>();
            if (layout == null)
                return;
            int rows = count <= 0 ? 1 : (count + 2) / 3;
            float height = rows * 232f;
            layout.minHeight = height;
            layout.preferredHeight = height;
        }

        static string ItemEffect(ItemCard card)
        {
            if (card == null)
                return string.Empty;
            var parts = new List<string>();
            if (card.Physical != 0)
                parts.Add(string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.tavern.effect_physical"), card.Physical));
            if (card.Magic != 0)
                parts.Add(string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.tavern.effect_magic"), card.Magic));
            if (System.Math.Abs(card.Range) > 0.001d)
                parts.Add(string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.tavern.effect_range"), card.Range.ToString("0.##", CultureInfo.InvariantCulture)));
            if (System.Math.Abs(card.CooldownReduction) > 0.001d)
            {
                int percent = (int)System.Math.Round(card.CooldownReduction * 100d, System.MidpointRounding.AwayFromZero);
                parts.Add(string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.tavern.effect_cooldown"), percent));
            }

            return string.Join(" · ", parts);
        }

        static void TrainBatch(Transform column, TMP_FontAsset font, CatalogDocument catalog, TMP_Text status, ProfileState profile, string heroId, int steps)
        {
            UiFactory.Button("TavernTrain" + steps.ToString(CultureInfo.InvariantCulture) + "_" + heroId, column, font, string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.tavern.train_batch"), steps), () =>
            {
                if (TavernBook.TryTrainBatch(profile, heroId, steps) > 0)
                    ProfileService.Save();
                Tavern(catalog, status);
            });
        }

        static string[] OwnedOffers(ProfileState profile)
        {
            if (profile == null || profile.Items == null)
                return new string[0];
            var ids = new string[profile.Items.Count];
            for (int i = 0; i < profile.Items.Count; i++)
                ids[i] = profile.Items[i].OfferId;
            return ids;
        }

        static string OriginLabel(ItemOrigin origin)
        {
            if (origin == ItemOrigin.Stars5)
                return Loc.Get("ui.v11.origin.stars5");
            if (origin == ItemOrigin.Stars10)
                return Loc.Get("ui.v11.origin.stars10");
            if (origin == ItemOrigin.Stars15)
                return Loc.Get("ui.v11.origin.stars15");
            if (origin == ItemOrigin.Boss)
                return Loc.Get("ui.v11.origin.boss");
            if (origin == ItemOrigin.Challenge)
                return Loc.Get("ui.v11.origin.challenge");
            if (origin == ItemOrigin.Secret)
                return Loc.Get("ui.v11.origin.secret");
            return string.Empty;
        }

        static void ShopButton(Transform column, TMP_FontAsset font, CatalogDocument catalog, TMP_Text status, ProfileState profile, string offerId, int price, string name, string effect)
        {
            string[] owned = OwnedOffers(profile);
            bool already = false;
            for (int i = 0; i < owned.Length; i++)
            {
                if (owned[i] == offerId)
                    already = true;
            }

            bool open = !already && (profile == null || V11Rules.CanBuy(offerId, profile.Stars, owned, profile.GrantedModels == null ? null : profile.GrantedModels.ToArray()));
            string priceLine = already
                ? Loc.Get("ui.tavern.owned")
                : open
                    ? string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.tavern.price"), price)
                    : string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.tavern.locked"), OriginLabel(V11Rules.OriginOf(offerId)));
            string caption = name + (string.IsNullOrEmpty(effect) ? string.Empty : "\n" + effect) + "\n" + priceLine;
            Button itemButton = UiFactory.Button("TavernItem_" + offerId, column, font, caption, () =>
            {
                bool bought = false;
                if (!open)
                {
                    if (status != null)
                        status.text = caption;
                }
                else if (profile == null || !TavernBook.TryRecruitItem(profile, offerId))
                {
                    if (status != null)
                        status.text = Loc.Get("ui.tavern.poor");
                }
                else
                {
                    ProfileService.Save();
                    bought = true;
                }

                Tavern(catalog, status);
                if (bought)
                    TavernMoments.Bought(name, effect);
            });
            itemButton.interactable = open;
            LayoutElement card = itemButton.GetComponent<LayoutElement>();
            if (card != null)
            {
                card.minHeight = 208f;
                card.preferredHeight = 208f;
            }

            ArtBindings.Stamp(itemButton, ArtBindings.ItemIcon(offerId), 64f);
        }

        static void ShowClasses(CatalogDocument catalog, TMP_Text status)
        {
            Transform column = Open();
            TMP_FontAsset font = UiFactory.FindFont();
            UiFactory.Label("TavernClassTitle", column, font, Loc.Get(_pickingSpec ? "ui.tavern.spec_title" : "ui.tavern.class_title"));
            string heroId = _classHeroId;
            RecruitedHero previewHero = TavernBook.FindHero(ProfileService.Profile, heroId);
            string previewRace = previewHero == null ? string.Empty : previewHero.RaceId;
            bool training = _trainingGate;
            bool spec = _pickingSpec;
            var picks = new List<string>();
            var names = new List<string>();
            if (spec)
            {
                ProfileState profile = ProfileService.Profile;
                RecruitedHero hero = TavernBook.FindHero(profile, heroId);
                var branches = new List<ClassCard>();
                if (hero != null)
                    V1Content.CopyBranches(hero.ClassId, branches);
                for (int i = 0; i < branches.Count; i++)
                {
                    picks.Add(branches[i].Id);
                    names.Add(branches[i].Name);
                }
            }
            else if (V1Content.IsLoaded)
            {
                var rank = new List<ClassCard>();
                V1Content.CopyRank(1, rank);
                for (int i = 0; i < rank.Count; i++)
                {
                    picks.Add(rank[i].Id);
                    names.Add(rank[i].Name);
                }
            }
            else
            {
                for (int i = 0; i < TavernRules.Classes.Length; i++)
                {
                    picks.Add(TavernRules.Classes[i]);
                    names.Add(Loc.Get("ui.class." + TavernRules.Classes[i]));
                }
            }

            for (int i = 0; i < picks.Count; i++)
            {
                string classId = picks[i];
                string label = names[i];
                string glance = ClassGlance.Line(classId);
                string caption = string.IsNullOrEmpty(glance) ? label : label + "\n" + glance;
                Button pick = UiFactory.Button("TavernPick_" + classId, column, font, caption, () =>
                {
                    ProfileState profile = ProfileService.Profile;
                    bool accepted = false;
                    if (profile != null && training)
                        accepted = TavernBook.TryTrain(profile, heroId, classId);
                    else if (profile != null && spec)
                        accepted = TavernBook.TryChooseSpec(profile, heroId, classId);
                    else if (profile != null)
                        accepted = TavernBook.TryChooseClass(profile, heroId, classId);
                    if (accepted)
                    {
                        ProfileService.Save();
                        if (status != null)
                            status.text = string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.tavern.class_chosen"), label);
                    }
                    else if (status != null && training)
                        status.text = Loc.Get("ui.tavern.poor");

                    _classHeroId = string.Empty;
                    _trainingGate = false;
                    _pickingSpec = false;
                    ReturnFromClass(catalog, status);
                });
                int previewLevel = spec ? V1Math.SpecializationLevel : V1Math.ClassLevel;
                string previewClass = spec && previewHero != null ? previewHero.ClassId : classId;
                string previewSpec = spec ? classId : string.Empty;
                LayoutElement pickLayout = pick.GetComponent<LayoutElement>();
                if (pickLayout != null)
                    pickLayout.preferredHeight = 168f;
                ArtBindings.Stamp(pick, ArtBindings.Character(previewRace, previewLevel, previewClass, previewSpec), 72f);
            }

            UiFactory.Button("TavernClassBack", column, font, Loc.Get("ui.common.back"), () =>
            {
                _classHeroId = string.Empty;
                _trainingGate = false;
                _pickingSpec = false;
                ReturnFromClass(catalog, status);
            });
        }

        static void ReturnFromClass(CatalogDocument catalog, TMP_Text status)
        {
            bool guild = _fromGuild;
            _fromGuild = false;
            if (guild)
                Guild(catalog, status);
            else
                Tavern(catalog, status);
        }

        public static void Guild(CatalogDocument catalog, TMP_Text status)
        {
            if (!string.IsNullOrEmpty(_classHeroId))
            {
                _fromGuild = true;
                ShowClasses(catalog, status);
                return;
            }

            Transform column = Open();
            TMP_FontAsset font = UiFactory.FindFont();
            ProfileState profile = ProfileService.Profile;
            UiFactory.Label("GuildTitle", column, font, Loc.Get("ui.guild.title"));
            UiFactory.Label("GuildRole", column, font, Loc.Get("ui.guild.role"));
            Transform filters = Pair("GuildFilters", column);
            UiFactory.Button("GuildFilter_all", filters, font, Loc.Get("ui.guild.all"), () =>
            {
                _guildRace = string.Empty;
                Guild(catalog, status);
            });
            UiFactory.Button("GuildSort_level", filters, font, Loc.Get("ui.guild.sort_level"), () =>
            {
                _guildSort = "level";
                Guild(catalog, status);
            });
            UiFactory.Button("GuildSort_power", filters, font, Loc.Get("ui.guild.sort_power"), () =>
            {
                _guildSort = "power";
                Guild(catalog, status);
            });
            UiFactory.Button("GuildSort_race", filters, font, Loc.Get("ui.guild.sort_race"), () =>
            {
                _guildSort = "race";
                Guild(catalog, status);
            });
            if (profile != null)
            {
                var seen = new List<string>();
                for (int i = 0; i < profile.Heroes.Count; i++)
                {
                    string race = profile.Heroes[i].RaceId;
                    if (!string.IsNullOrEmpty(race) && !seen.Contains(race))
                        seen.Add(race);
                }

                if (seen.Count > 0)
                {
                    Transform races = Pair("GuildRaces", column);
                    for (int i = 0; i < seen.Count; i++)
                    {
                        string raceId = seen[i];
                        UiFactory.Button("GuildRace_" + raceId, races, font, RaceLabel(raceId), () =>
                        {
                            _guildRace = raceId;
                            Guild(catalog, status);
                        });
                    }
                }
            }

            var heroes = new List<RecruitedHero>();
            if (profile != null)
            {
                for (int i = 0; i < profile.Heroes.Count; i++)
                {
                    RecruitedHero hero = profile.Heroes[i];
                    if (string.IsNullOrEmpty(_guildRace) || hero.RaceId == _guildRace)
                        heroes.Add(hero);
                }

                heroes.Sort(CompareHeroes);
            }

            if (heroes.Count == 0)
                UiFactory.Label("GuildEmpty", column, font, Loc.Get("ui.guild.empty"));
            else
            {
                Transform grid = ItemGrid(column);
                for (int i = 0; i < heroes.Count; i++)
                    GuildCard(grid, font, catalog, status, profile, heroes[i]);
                SizeGrid(grid, heroes.Count);
            }

            if (!string.IsNullOrEmpty(_guildHeroId) && profile != null)
                GuildDetail(column, font, catalog, status, profile, TavernBook.FindHero(profile, _guildHeroId));
            UiFactory.Button("GuildBack", column, font, Loc.Get("ui.common.back"), () =>
            {
                _guildHeroId = string.Empty;
                Close();
            });
        }

        static int CompareHeroes(RecruitedHero left, RecruitedHero right)
        {
            ProfileState profile = ProfileService.Profile;
            if (_guildSort == "power")
            {
                int power = (TavernBook.PhysicalOf(profile, right) + TavernBook.MagicOf(profile, right))
                    - (TavernBook.PhysicalOf(profile, left) + TavernBook.MagicOf(profile, left));
                if (power != 0)
                    return power;
            }
            else if (_guildSort == "race")
            {
                int race = string.CompareOrdinal(left.RaceId, right.RaceId);
                if (race != 0)
                    return race;
            }

            int level = right.Level - left.Level;
            return level != 0 ? level : string.CompareOrdinal(left.Id, right.Id);
        }

        static void GuildCard(Transform parent, TMP_FontAsset font, CatalogDocument catalog, TMP_Text status, ProfileState profile, RecruitedHero hero)
        {
            string caption = HeroName(hero) + "\n"
                + string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.company.level"), hero.Level) + "\n"
                + RaceLabel(hero.RaceId) + " · " + ClassLabel(hero);
            Button card = UiFactory.Button("Guild_" + hero.Id, parent, font, caption, () =>
            {
                _guildHeroId = hero.Id;
                Guild(catalog, status);
            });
            LayoutElement layout = card.GetComponent<LayoutElement>();
            if (layout != null)
            {
                layout.minHeight = 208f;
                layout.preferredHeight = 208f;
            }

            ArtBindings.Stamp(card, ArtBindings.Character(hero.RaceId, hero.Level, hero.ClassId, hero.SpecializationId), 72f);
        }

        static void GuildDetail(Transform column, TMP_FontAsset font, CatalogDocument catalog, TMP_Text status, ProfileState profile, RecruitedHero hero)
        {
            if (hero == null)
                return;
            string heroId = hero.Id;
            UiFactory.Label("GuildDetail", column, font, string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.guild.power"), TavernBook.PhysicalOf(profile, hero) + TavernBook.MagicOf(profile, hero)));
            var field = new GameObject("GuildName", typeof(RectTransform));
            field.transform.SetParent(column, false);
            var image = field.AddComponent<Image>();
            image.color = new Color(0.14f, 0.12f, 0.09f, 1f);
            var fieldLayout = field.AddComponent<LayoutElement>();
            fieldLayout.minHeight = 112f;
            fieldLayout.preferredHeight = 112f;
            var input = field.AddComponent<TMP_InputField>();
            var textObject = new GameObject("Text", typeof(RectTransform));
            textObject.transform.SetParent(field.transform, false);
            var textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(16f, 8f);
            textRect.offsetMax = new Vector2(-16f, -8f);
            var text = textObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = 28f;
            text.color = UiFactory.Ink;
            input.textComponent = text;
            input.text = hero.Name ?? string.Empty;
            input.characterLimit = 24;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.onEndEdit.AddListener(value =>
            {
                if (TavernBook.TryRename(profile, heroId, value))
                    ProfileService.Save();
                Guild(catalog, status);
            });
            int trainCost = V1Math.TrainingCost(hero.Level);
            if (hero.Level == V1Math.ClassLevel - 1 || (hero.Level == V1Math.SpecializationLevel - 1 && !string.IsNullOrEmpty(hero.ClassId)))
            {
                UiFactory.Button("GuildTrain_" + heroId, column, font, string.Format(CultureInfo.InvariantCulture, Loc.Get(hero.Level < V1Math.ClassLevel ? "ui.tavern.train_class" : "ui.tavern.train_spec"), trainCost), () =>
                {
                    _classHeroId = heroId;
                    _trainingGate = true;
                    _pickingSpec = hero.Level >= V1Math.ClassLevel;
                    _fromGuild = true;
                    Guild(catalog, status);
                });
            }
            else if (hero.Level < V1Math.LevelCap)
            {
                UiFactory.Button("GuildTrain_" + heroId, column, font, string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.tavern.train"), hero.Level + 1, trainCost), () =>
                {
                    if (TavernBook.TryTrain(profile, heroId, string.Empty))
                        ProfileService.Save();
                    else if (status != null)
                        status.text = Loc.Get("ui.tavern.poor");
                    Guild(catalog, status);
                });
                int[] batches = { 5, 10, 99 };
                for (int b = 0; b < batches.Length; b++)
                {
                    int steps = batches[b];
                    int quote = TavernBook.QuoteTraining(profile, heroId, steps);
                    if (quote <= 0)
                        continue;
                    UiFactory.Button("GuildTrain" + steps + "_" + heroId, column, font, "+" + steps.ToString(CultureInfo.InvariantCulture) + " · " + quote.ToString(CultureInfo.InvariantCulture), () =>
                    {
                        if (TavernBook.TryTrainMany(profile, heroId, steps) > 0)
                            ProfileService.Save();
                        Guild(catalog, status);
                    });
                }
            }
        }

        static string HeroName(RecruitedHero hero)
        {
            if (hero != null && !string.IsNullOrEmpty(hero.Name))
                return hero.Name;
            return hero == null ? string.Empty : RaceLabel(hero.RaceId);
        }

        static void Appearances(CatalogDocument catalog)
        {
            Transform column = Open();
            TMP_FontAsset font = UiFactory.FindFont();
            UiFactory.Label("AppearanceTitle", column, font, Loc.Get("ui.company.appearances"));
            string[] races =
            {
                "dwarf", "elf", "groshak", "korax", "lincer", "goblin", "draxxis", "human", "orc", "gnoll"
            };
            for (int i = 0; i < races.Length; i++)
            {
                string raceId = races[i];
                Button card = UiFactory.Button("Appearance_" + raceId, column, font, RaceLabel(raceId), () => { });
                ArtBindings.Stamp(card, ArtBindings.Body(raceId), 96f);
            }

            UiFactory.Button("AppearanceBack", column, font, Loc.Get("ui.common.back"), () => Company(catalog, null));
        }

        static string RaceLabel(string raceId)
        {
            if (V1Content.IsLoaded)
            {
                RaceCard race = V1Content.FindRace(raceId);
                if (race != null && !string.IsNullOrEmpty(race.Name))
                    return race.Name;
            }

            return Loc.Get("ui.race." + raceId);
        }

        static string ClassLabel(RecruitedHero hero)
        {
            if (string.IsNullOrEmpty(hero.ClassId))
                return Loc.Get("ui.tavern.noclass");
            string name = ClassName(hero.ClassId);
            if (!string.IsNullOrEmpty(hero.SpecializationId))
                name = name + " · " + ClassName(hero.SpecializationId);
            return string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.tavern.class_chosen"), name);
        }

        static string ClassName(string id)
        {
            if (V1Content.IsLoaded)
            {
                ClassCard card = V1Content.FindClass(id);
                if (card != null && !string.IsNullOrEmpty(card.Name))
                    return card.Name;
            }

            string key = "ui.class." + id;
            string text = Loc.Get(key);
            return text == key ? id : text;
        }

        static string ItemLabel(string offerId)
        {
            if (V1Content.IsLoaded)
            {
                ItemCard card = V1Content.FindItem(offerId);
                if (card != null)
                    return card.Name;
            }

            string key = "ui.tavern.item_name." + offerId;
            string text = Loc.Get(key);
            return text == key ? offerId : text;
        }

        static void History(CatalogDocument catalog, TMP_Text status)
        {
            Transform column = Open();
            TMP_FontAsset font = UiFactory.FindFont();
            UiFactory.Label("HistoryTitle", column, font, Loc.Get("ui.history.title"));
            ProfileState profile = ProfileService.Profile;
            List<RunNote> notes = profile == null ? null : profile.History;
            if (notes == null || notes.Count == 0)
                UiFactory.Label("HistoryEmpty", column, font, Loc.Get("ui.history.empty"));
            else
            {
                for (int i = 0; i < notes.Count; i++)
                {
                    RunNote note = notes[i];
                    string line = string.Format(
                        CultureInfo.InvariantCulture,
                        Loc.Get("ui.history.line"),
                        note.RouteId,
                        note.Wave,
                        note.Gold,
                        note.Finish);
                    UiFactory.Label("History_" + i, column, font, line);
                }
            }

            UiFactory.Button("HistoryBack", column, font, Loc.Get("ui.common.back"), () => Settings(catalog, status));
        }

        static string ProjectionLine(ProfileState profile, RecruitedHero hero)
        {
            return string.Format(
                CultureInfo.InvariantCulture,
                Loc.Get("ui.company.projection"),
                TavernBook.PhysicalAt(profile, hero, 36),
                TavernBook.MagicAt(profile, hero, 36),
                TavernBook.PhysicalAt(profile, hero, 67),
                TavernBook.MagicAt(profile, hero, 67),
                TavernBook.PhysicalAt(profile, hero, 99),
                TavernBook.MagicAt(profile, hero, 99));
        }

        static string EquipCaption(ProfileState profile, RecruitedHero hero, OwnedItem item, string name)
        {
            GearShift shift = TavernBook.Shift(profile, hero, item == null ? string.Empty : item.OfferId);
            return name + "  " + ShiftText(shift);
        }

        static string ShiftText(GearShift shift)
        {
            var text = new System.Text.StringBuilder();
            AppendShift(text, "F", shift.Physical.ToString(CultureInfo.InvariantCulture), shift.Physical != 0);
            AppendShift(text, "M", shift.Magic.ToString(CultureInfo.InvariantCulture), shift.Magic != 0);
            AppendShift(text, "R", shift.Range.ToString("0.##", CultureInfo.InvariantCulture), System.Math.Abs(shift.Range) >= 0.05d);
            AppendShift(text, "C", shift.Cooldown.ToString("0.##", CultureInfo.InvariantCulture), System.Math.Abs(shift.Cooldown) >= 0.005d);
            return text.Length == 0 ? "=" : text.ToString();
        }

        static void AppendShift(System.Text.StringBuilder text, string label, string value, bool show)
        {
            if (!show)
                return;
            if (text.Length > 0)
                text.Append(' ');
            text.Append(label);
            if (!value.StartsWith("-", System.StringComparison.Ordinal))
                text.Append('+');
            text.Append(value);
        }

        static string GearLabel(ProfileState profile, RecruitedHero hero)
        {
            return ItemNameOf(profile, hero.WeaponId) + " / " + ItemNameOf(profile, hero.ArmorId) + " / " + ItemNameOf(profile, hero.AccessoryId);
        }

        static string ItemNameOf(ProfileState profile, string itemId)
        {
            OwnedItem item = TavernBook.FindItem(profile, itemId);
            if (item == null)
                return Loc.Get("ui.tavern.none");
            return ItemLabel(item.OfferId);
        }

        static Transform Open()
        {
            Close();
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            Transform parent = canvas != null ? canvas.transform : null;
            RectTransform panel = UiFactory.Full("MenuOverlay", parent);
            return UiFactory.Column(panel);
        }
    }
}
