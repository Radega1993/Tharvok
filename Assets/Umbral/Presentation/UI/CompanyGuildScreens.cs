using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TMPro;
using Umbral.Application.Catalog;
using Umbral.Application.Content;
using Umbral.Application.Progression;
using Umbral.Domain.Combat;
using Umbral.Domain.Content;
using Umbral.Domain.Progression;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Umbral.Presentation.UI
{
    public static class CompanyGuildScreens
    {
        static readonly Color Ivory = new Color(0.95f, 0.91f, 0.82f, 1f);
        static readonly Color Panel = new Color(0.10f, 0.125f, 0.13f, 0.94f);
        static readonly Color Selected = new Color(0.17f, 0.19f, 0.125f, 1f);
        static readonly Color Gold = new Color(0.94f, 0.76f, 0.36f, 1f);
        static readonly Color Magic = new Color(0.33f, 0.57f, 0.63f, 1f);
        static string _heroId = string.Empty;
        static string _search = string.Empty;
        static string _race = string.Empty;
        static string _class = string.Empty;
        static string _sort = "level";
        static int _formation;
        static bool _gear;
        static string _slot = "weapon";
        static string _gearQuery = string.Empty;
        static string _transfer = string.Empty;
        static bool _replace;

        public static void ShowCompany(CatalogDocument catalog, TMP_Text status)
        {
            ProfileState profile = ProfileService.Profile;
            if (profile != null)
                CompanyRoster.Normalize(profile);
            RectTransform root = Shell();
            TMP_FontAsset font = UiFactory.FindFont();
            Header(root, font, catalog, status, "company");
            List<RecruitedHero> members = CompanyRoster.Members(profile);
            Keep(members, profile);
            RectTransform body = Band(root, "CompanyBody", 0.12f, 0.91f);
            RectTransform list = Pane(body, "CompanyList", 0f, 0.69f);
            RectTransform detail = Pane(body, "CompanyDetail", 0.69f, 1f);
            Title(list, font, Loc.Get("ui.company.yours"), string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.company.ready"), members.Count));
            Slots(list, font, catalog, status, profile, members);
            Inspector(detail, font, catalog, status, profile, Find(profile, _heroId), true);
            Footer(root, font, catalog, status, profile);
            if (_gear)
                Gear(root, font, catalog, status, profile);
            if (!string.IsNullOrEmpty(_transfer))
                ConfirmTransfer(root, font, catalog, status, profile);
        }

        public static void ShowGuild(CatalogDocument catalog, TMP_Text status)
        {
            ProfileState profile = ProfileService.Profile;
            if (profile != null)
                CompanyRoster.Normalize(profile);
            RectTransform root = Shell();
            TMP_FontAsset font = UiFactory.FindFont();
            Header(root, font, catalog, status, "guild");
            BindBanner(root, catalog, status);
            RectTransform body = Band(root, "GuildBody", 0.10f, 0.91f);
            TravelerPresence.PlacePaw(root, 2, status);
            RectTransform list = Pane(body, "GuildList", 0f, 0.61f);
            RectTransform detail = Pane(body, "GuildDetail", 0.61f, 1f);
            int count = profile == null || profile.Heroes == null ? 0 : profile.Heroes.Count;
            Title(list, font, Loc.Get("ui.guild.hall"), string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.guild.count"), count));
            Filters(list, font, catalog, status, profile);
            List<RecruitedHero> shown = Filtered(profile);
            Keep(shown, profile);
            Roster(list, font, catalog, status, profile, shown);
            GuildInspector(detail, font, catalog, status, profile, Find(profile, _heroId));
            if (_replace)
                Replace(root, font, catalog, status, profile);
            if (!string.IsNullOrEmpty(_transfer))
                ConfirmTransfer(root, font, catalog, status, profile);
            RectTransform guildFoot = Band(root, "GuildFooter", 0f, 0.09f);
            Button guildBack = UiFactory.Button("GuildBack", guildFoot, font, Loc.Get("ui.common.back"), MenuPanels.Close);
            var guildBackRect = guildBack.GetComponent<RectTransform>();
            guildBackRect.anchorMin = new Vector2(0.78f, 0.12f);
            guildBackRect.anchorMax = new Vector2(0.98f, 0.88f);
            guildBackRect.offsetMin = Vector2.zero;
            guildBackRect.offsetMax = Vector2.zero;
            LayoutElement guildBackLayout = guildBack.GetComponent<LayoutElement>();
            if (guildBackLayout != null)
                guildBackLayout.ignoreLayout = true;
            if (profile == null || !HiddenTravelers.Has(profile, HiddenTravelers.Forge))
            {
                Button anvil = UiFactory.Button("GuildAnvil", guildFoot, font, "Yunque", () => TravelerPresence.TapAnvil(catalog, status));
                RectTransform anvilRect = anvil.GetComponent<RectTransform>();
                anvilRect.anchorMin = new Vector2(0.02f, 0.12f);
                anvilRect.anchorMax = new Vector2(0.16f, 0.88f);
                anvilRect.offsetMin = Vector2.zero;
                anvilRect.offsetMax = Vector2.zero;
                LayoutElement anvilLayout = anvil.GetComponent<LayoutElement>();
                if (anvilLayout != null)
                    anvilLayout.ignoreLayout = true;
            }
            Transform paw = root.Find("TravelerPaw_2");
            if (paw != null)
                paw.SetAsLastSibling();
        }

        public static void FillBattleCompany(
            RectTransform panel,
            ProfileState profile,
            string selectedId,
            UnityAction<string> select,
            UnityAction<string, bool> change,
            UnityAction close)
        {
            if (panel == null)
                return;
            TMP_FontAsset font = UiFactory.FindFont();
            List<RecruitedHero> members = CompanyRoster.Members(profile);
            var bench = new List<RecruitedHero>();
            if (profile != null && profile.Heroes != null)
            {
                for (int i = 0; i < profile.Heroes.Count; i++)
                {
                    RecruitedHero hero = profile.Heroes[i];
                    if (hero != null && !CompanyRoster.Contains(profile, hero.Id))
                        bench.Add(hero);
                }
            }

            RecruitedHero selected = Find(profile, selectedId);
            if (selected == null && members.Count > 0)
                selected = members[0];
            if (selected == null && bench.Count > 0)
                selected = bench[0];
            string shownId = selected == null ? string.Empty : selected.Id;

            RectTransform body = Band(panel, "BattleCompanyBody", 0.11f, 0.90f);
            RectTransform list = Pane(body, "BattleCompanyList", 0f, 0.62f);
            RectTransform detail = Pane(body, "BattleCompanyDetail", 0.62f, 1f);
            Title(list, font, Loc.Get("ui.battle.company_title"), members.Count.ToString(CultureInfo.InvariantCulture) + "/" + CompanyRoster.Cap.ToString(CultureInfo.InvariantCulture));
            Transform content = BattleRosterScroll(list);
            BattleGrid(content, font, profile, members, shownId, select);
            Heading(content, font, Loc.Get("ui.battle.bench"));
            BattleGrid(content, font, profile, bench, shownId, select);

            RectTransform column = InspectorColumn(detail);
            if (selected == null)
                Line(column, font, Loc.Get("ui.company.empty"));
            else
            {
                Stamp(column, ArtBindings.Character(selected.RaceId, selected.Level, selected.ClassId, selected.SpecializationId), 0.28f, true);
                Line(column, font, HeroName(selected) + "\n" + RaceTitle(selected.RaceId) + " · " + ClassTitle(selected) + "\n" + LevelText(selected) + " / 99 · " + Grade(selected));
                Stats(column, font, profile, selected);
                Line(column, font, Loc.Get("ui.guild.growth") + "\n" + Loc.Get("ui.stat.physical") + " +" + selected.PhysicalGrowth.ToString(CultureInfo.CurrentCulture) + "    " + Loc.Get("ui.stat.magic") + " +" + selected.MagicGrowth.ToString(CultureInfo.CurrentCulture));
                int physical = Mathf.RoundToInt((float)(TavernRules.Aptitude(selected.RaceId, true, selected.PhysicalBase, selected.PhysicalGrowth) * 100d));
                int magic = Mathf.RoundToInt((float)(TavernRules.Aptitude(selected.RaceId, false, selected.MagicBase, selected.MagicGrowth) * 100d));
                Line(column, font, Loc.Get("ui.guild.potential") + " F " + physical.ToString(CultureInfo.InvariantCulture) + "%   M " + magic.ToString(CultureInfo.InvariantCulture) + "%");
                BattleGear(column, font, profile, selected);
                KitLine(column, font, selected);
                bool inside = CompanyRoster.Contains(profile, selected.Id);
                string id = selected.Id;
                Button action = UiFactory.Button(
                    inside ? "CompanyOut_" + id : "CompanyIn_" + id,
                    column,
                    font,
                    Loc.Get(inside ? "ui.battle.remove" : "ui.battle.add"),
                    () =>
                    {
                        if (change != null)
                            change(id, !inside);
                    });
                if (!inside && members.Count >= CompanyRoster.Cap)
                    action.interactable = false;
            }

            RectTransform foot = Band(panel, "BattleCompanyFoot", 0.01f, 0.10f);
            Button back = UiFactory.Button("CompanyClose", foot, font, Loc.Get("ui.common.back"), close);
            RectTransform backRect = back.GetComponent<RectTransform>();
            backRect.anchorMin = new Vector2(0.78f, 0.12f);
            backRect.anchorMax = new Vector2(0.98f, 0.88f);
            backRect.offsetMin = Vector2.zero;
            backRect.offsetMax = Vector2.zero;
            LayoutElement backLayout = back.GetComponent<LayoutElement>();
            if (backLayout != null)
                backLayout.ignoreLayout = true;
        }

        static Transform BattleRosterScroll(RectTransform pane)
        {
            var viewport = new GameObject("BattleRosterScroll", typeof(RectTransform));
            viewport.transform.SetParent(pane, false);
            var view = viewport.GetComponent<RectTransform>();
            view.anchorMin = new Vector2(0.03f, 0.02f);
            view.anchorMax = new Vector2(0.97f, 0.88f);
            view.offsetMin = Vector2.zero;
            view.offsetMax = Vector2.zero;
            viewport.AddComponent<RectMask2D>();
            var hit = viewport.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0.01f);
            var scroll = viewport.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 28f;
            scroll.viewport = view;
            var content = new GameObject("BattleRosterContent", typeof(RectTransform));
            content.transform.SetParent(viewport.transform, false);
            var contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(0f, 0f);
            var layout = content.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.padding = new RectOffset(4, 4, 4, 12);
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = content.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = contentRect;
            return content.transform;
        }

        static void Heading(Transform parent, TMP_FontAsset font, string value)
        {
            TMP_Text text = Line(parent, font, value);
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Left;
        }

        static void BattleGrid(Transform parent, TMP_FontAsset font, ProfileState profile, List<RecruitedHero> heroes, string selectedId, UnityAction<string> select)
        {
            if (heroes == null || heroes.Count == 0)
                return;
            const int columns = 3;
            int rows = (heroes.Count + columns - 1) / columns;
            float height = rows * 222f + 16f;
            var gridGo = new GameObject("BattleCards", typeof(RectTransform));
            gridGo.transform.SetParent(parent, false);
            var grid = gridGo.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(196f, 210f);
            grid.spacing = new Vector2(12f, 12f);
            grid.padding = new RectOffset(8, 8, 4, 8);
            grid.childAlignment = TextAnchor.UpperLeft;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = columns;
            var layout = gridGo.AddComponent<LayoutElement>();
            layout.minHeight = height;
            layout.preferredHeight = height;
            layout.flexibleWidth = 1f;
            for (int i = 0; i < heroes.Count; i++)
            {
                RecruitedHero hero = heroes[i];
                if (hero == null)
                    continue;
                string heroId = hero.Id;
                Button card = Face(gridGo.transform, "BattleHero_" + heroId, heroId == selectedId);
                card.onClick.AddListener(() =>
                {
                    if (select != null)
                        select(heroId);
                });
                Stamp(card.transform, ArtBindings.Character(hero.RaceId, hero.Level, hero.ClassId, hero.SpecializationId), 0.52f);
                Caption(card.transform, font, HeroName(hero) + "\n" + LevelText(hero) + " · " + ClassTitle(hero));
                Badge(card.transform, font, profile, hero);
            }
        }

        static void BattleGear(RectTransform parent, TMP_FontAsset font, ProfileState profile, RecruitedHero hero)
        {
            var rowGo = new GameObject("WornGear", typeof(RectTransform));
            rowGo.transform.SetParent(parent, false);
            var row = rowGo.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 6f;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = true;
            row.childForceExpandHeight = true;
            var layout = rowGo.AddComponent<LayoutElement>();
            layout.minHeight = 78f;
            layout.preferredHeight = 78f;
            layout.flexibleWidth = 1f;
            BattleWorn(rowGo.transform, font, profile, hero, "weapon");
            BattleWorn(rowGo.transform, font, profile, hero, "armor");
            BattleWorn(rowGo.transform, font, profile, hero, "accessory");
        }

        static void BattleWorn(Transform parent, TMP_FontAsset font, ProfileState profile, RecruitedHero hero, string slot)
        {
            string itemId = slot == "armor" ? hero.ArmorId : slot == "accessory" ? hero.AccessoryId : hero.WeaponId;
            OwnedItem worn = TavernBook.FindItem(profile, itemId);
            string offer = worn == null ? string.Empty : worn.OfferId;
            var go = new GameObject("Worn_" + slot, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = new Color(0.1f, 0.11f, 0.1f, 0.9f);
            image.raycastTarget = false;
            go.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Picture(go.transform, SlotIcon(slot, offer), 0.04f, 0.1f, 0.42f, 0.9f);
            string name = string.IsNullOrEmpty(offer) ? Loc.Get("ui.battle.empty_slot") : ItemTitle(offer);
            var caption = Note(go.transform, font, Loc.Get("ui.slot." + slot) + "\n" + name, 14f);
            caption.alignment = TextAlignmentOptions.MidlineLeft;
            var rect = caption.rectTransform;
            rect.anchorMin = new Vector2(0.44f, 0.06f);
            rect.anchorMax = new Vector2(0.98f, 0.94f);
        }

        static void Slots(RectTransform parent, TMP_FontAsset font, CatalogDocument catalog, TMP_Text status, ProfileState profile, List<RecruitedHero> members)
        {
            for (int i = 0; i < 6; i++)
            {
                int column = i % 3;
                int row = i / 3;
                var slot = new GameObject("CompanySlot_" + i.ToString(CultureInfo.InvariantCulture), typeof(RectTransform));
                slot.transform.SetParent(parent, false);
                var rect = slot.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0.02f + column * 0.32f, 0.46f - row * 0.42f);
                rect.anchorMax = new Vector2(0.32f + column * 0.32f, 0.86f - row * 0.42f);
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                RecruitedHero hero = i < members.Count ? members[i] : null;
                if (hero == null)
                {
                    Button button = Face(slot.transform, "CompanyAdd_" + i.ToString(CultureInfo.InvariantCulture), false);
                    button.onClick.AddListener(() => { _replace = false; ShowGuild(catalog, status); });
                    Stamp(button.transform, ArtBindings.Body(string.Empty), 0.62f);
                    Caption(button.transform, font, Loc.Get("ui.company.add"));
                    continue;
                }

                string heroId = hero.Id;
                Button card = Face(slot.transform, "CompanyHero_" + heroId, heroId == _heroId);
                card.onClick.AddListener(() => { _heroId = heroId; ShowCompany(catalog, status); });
                Stamp(card.transform, ArtBindings.Character(hero.RaceId, hero.Level, hero.ClassId, hero.SpecializationId), 0.58f);
                Caption(card.transform, font, HeroName(hero) + "\n" + LevelText(hero) + " · " + ClassTitle(hero));
                Badge(card.transform, font, profile, hero);
            }
        }

        static void Roster(RectTransform parent, TMP_FontAsset font, CatalogDocument catalog, TMP_Text status, ProfileState profile, List<RecruitedHero> shown)
        {
            var scrollHost = new GameObject("GuildScroll", typeof(RectTransform));
            scrollHost.transform.SetParent(parent, false);
            var host = scrollHost.GetComponent<RectTransform>();
            host.anchorMin = new Vector2(0.03f, 0.02f);
            host.anchorMax = new Vector2(0.97f, 0.72f);
            host.offsetMin = Vector2.zero;
            host.offsetMax = Vector2.zero;
            if (shown.Count == 0)
            {
                Caption(scrollHost.transform, font, Loc.Get(profile == null || profile.Heroes == null || profile.Heroes.Count == 0 ? "ui.guild.empty" : "ui.guild.none"));
                if (profile != null && profile.Heroes != null && profile.Heroes.Count > 0)
                    UiFactory.Button("GuildClearFilters", scrollHost.transform, font, Loc.Get("ui.guild.clear"), () => { _search = string.Empty; _race = string.Empty; _class = string.Empty; ShowGuild(catalog, status); });
                return;
            }

            var content = new GameObject("GuildCards", typeof(RectTransform));
            content.transform.SetParent(scrollHost.transform, false);
            var contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            float width = 860f;
            Canvas canvas = UiFactory.SceneCanvas();
            if (canvas != null)
            {
                float canvasWidth = canvas.GetComponent<RectTransform>().rect.width;
                if (canvasWidth > 200f)
                    width = canvasWidth * 0.56f - 72f;
            }

            int columns = width < 540f ? 2 : width < 800f ? 3 : 4;
            float cell = Mathf.Floor((width - 28f - 12f * (columns - 1)) / columns);
            var grid = content.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(Mathf.Clamp(cell, 150f, 240f), 210f);
            grid.spacing = new Vector2(12f, 12f);
            grid.padding = new RectOffset(14, 8, 8, 8);
            grid.childAlignment = TextAnchor.UpperLeft;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = columns;
            var fitter = content.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = scrollHost.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.viewport = host;
            scroll.content = contentRect;
            scrollHost.AddComponent<RectMask2D>();
            for (int i = 0; i < shown.Count; i++)
            {
                RecruitedHero hero = shown[i];
                string heroId = hero.Id;
                Button card = Face(content.transform, "GuildHero_" + heroId, heroId == _heroId);
                card.onClick.AddListener(() => { _heroId = heroId; ShowGuild(catalog, status); });
                var layout = card.gameObject.AddComponent<LayoutElement>();
                layout.minHeight = 48f;
                Stamp(card.transform, ArtBindings.Character(hero.RaceId, hero.Level, hero.ClassId, hero.SpecializationId), 0.52f);
                string mark = CompanyRoster.Contains(profile, heroId) ? Loc.Get("ui.company.in") + "\n" : string.Empty;
                Caption(card.transform, font, mark + HeroName(hero) + "\n" + LevelText(hero) + " · " + ClassTitle(hero));
                Badge(card.transform, font, profile, hero);
            }
        }

        static void Inspector(RectTransform parent, TMP_FontAsset font, CatalogDocument catalog, TMP_Text status, ProfileState profile, RecruitedHero hero, bool company)
        {
            RectTransform column = InspectorColumn(parent);
            if (hero == null)
            {
                Line(column, font, Loc.Get("ui.company.empty"));
                return;
            }

            Stamp(column, ArtBindings.Character(hero.RaceId, hero.Level, hero.ClassId, hero.SpecializationId), 0.34f, true);
            string id = hero.Id;
            Line(column, font, HeroName(hero) + "\n" + RaceTitle(hero.RaceId) + " · " + ClassTitle(hero) + "\n" + Loc.Get("ui.company.grade") + " " + Grade(hero));
            NameField(column, font, catalog, status, profile, hero, false);
            Stats(column, font, profile, hero);
            GearRow(column, font, catalog, status, profile, hero);
            KitLine(column, font, hero);
            if (company)
                UiFactory.Button("CompanyGearEdit_" + id, column, font, Loc.Get("ui.company.edit_gear"), () => { _gear = true; _slot = "weapon"; ShowCompany(catalog, status); });
        }

        static void GuildInspector(RectTransform parent, TMP_FontAsset font, CatalogDocument catalog, TMP_Text status, ProfileState profile, RecruitedHero hero)
        {
            RectTransform column = InspectorColumn(parent);
            if (profile == null || hero == null)
            {
                Line(column, font, Loc.Get("ui.guild.empty"));
                UiFactory.Button("GuildBackInline", column, font, Loc.Get("ui.common.back"), MenuPanels.Close);
                return;
            }

            Stamp(column, ArtBindings.Character(hero.RaceId, hero.Level, hero.ClassId, hero.SpecializationId), 0.28f, true);
            Line(column, font, HeroName(hero) + "\n" + RaceTitle(hero.RaceId) + " · " + ClassTitle(hero) + "\n" + LevelText(hero) + " / 99 · " + Grade(hero));
            NameField(column, font, catalog, status, profile, hero, true);
            Stats(column, font, profile, hero);
            Line(column, font, Loc.Get("ui.guild.growth") + "\n" + Loc.Get("ui.stat.physical") + " +" + hero.PhysicalGrowth.ToString(CultureInfo.CurrentCulture) + "    " + Loc.Get("ui.stat.magic") + " +" + hero.MagicGrowth.ToString(CultureInfo.CurrentCulture));
            Line(column, font, Loc.Get("ui.company.projection_short") + " " + hero.Level.ToString(CultureInfo.InvariantCulture) + " · 36 · 67 · 99");
            string heroId = hero.Id;
            bool classGate = hero.Level == V1Math.ClassLevel - 1;
            bool specGate = hero.Level == V1Math.SpecializationLevel - 1 && !string.IsNullOrEmpty(hero.ClassId);
            if (classGate || specGate)
            {
                int cost = V1Math.TrainingCost(hero.Level);
                string key = specGate ? "ui.tavern.train_spec" : "ui.tavern.train_class";
                UiFactory.Button("GuildClass_" + heroId, column, font, string.Format(CultureInfo.InvariantCulture, Loc.Get(key), cost), () => MenuPanels.RequestClass(catalog, status, heroId, specGate));
            }
            else if (hero.Level < V1Math.LevelCap)
            {
                int room = TavernBook.StepsBeforeChoice(profile, heroId);
                Transform row = TrainRow(column);
                Train(row, font, catalog, status, profile, hero, 1, TavernBook.QuoteTraining(profile, heroId, 1));
                if (room >= 5)
                    Train(row, font, catalog, status, profile, hero, 5, TavernBook.QuoteTraining(profile, heroId, 5));
                if (room > 1)
                {
                    int quote = TavernBook.QuoteTraining(profile, heroId, room);
                    int target = hero.Level + room;
                    if (quote > 0)
                        FitTrain(UiFactory.Button("GuildTrainUntil_" + heroId, row, font, string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.guild.until"), target, quote), () => TrainSteps(catalog, status, profile, heroId, room)));
                }
            }
            int physical = Mathf.RoundToInt((float)(TavernRules.Aptitude(hero.RaceId, true, hero.PhysicalBase, hero.PhysicalGrowth) * 100d));
            int magic = Mathf.RoundToInt((float)(TavernRules.Aptitude(hero.RaceId, false, hero.MagicBase, hero.MagicGrowth) * 100d));
            Line(column, font, Loc.Get("ui.guild.potential") + " F " + physical.ToString(CultureInfo.InvariantCulture) + "%   M " + magic.ToString(CultureInfo.InvariantCulture) + "%");
            UiFactory.Button("GuildGear_" + heroId, column, font, Loc.Get("ui.guild.see_gear"), () => { _gear = true; ShowCompany(catalog, status); });
            if (CompanyRoster.Contains(profile, heroId))
            {
                Line(column, font, Loc.Get("ui.company.in"));
                UiFactory.Button("GuildLeave_" + heroId, column, font, Loc.Get("ui.company.out"), () =>
                {
                    CompanyRoster.TryRemove(profile, heroId);
                    ProfileService.Save();
                    ShowGuild(catalog, status);
                });
            }
            else if (CompanyRoster.Members(profile).Count < CompanyRoster.Cap)
            {
                UiFactory.Button("GuildJoin_" + heroId, column, font, Loc.Get("ui.guild.join"), () =>
                {
                    CompanyRoster.TryAdd(profile, heroId);
                    ProfileService.Save();
                    ShowGuild(catalog, status);
                });
            }
            else
                UiFactory.Button("GuildSwap_" + heroId, column, font, Loc.Get("ui.guild.swap"), () => { _replace = true; ShowGuild(catalog, status); });
        }

        static Transform TrainRow(Transform parent)
        {
            var go = new GameObject("GuildTrainRow", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var layout = go.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            var element = go.AddComponent<LayoutElement>();
            element.minHeight = 76f;
            element.preferredHeight = 84f;
            element.flexibleWidth = 1f;
            element.flexibleHeight = 0f;
            return go.transform;
        }

        static void FitTrain(Button button)
        {
            if (button == null)
                return;
            LayoutElement layout = button.GetComponent<LayoutElement>();
            if (layout != null)
            {
                layout.minWidth = 0f;
                layout.preferredWidth = 0f;
                layout.minHeight = 72f;
                layout.preferredHeight = 76f;
                layout.flexibleWidth = 1f;
                layout.flexibleHeight = 0f;
            }

            TMP_Text label = button.GetComponentInChildren<TMP_Text>();
            if (label == null)
                return;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 13f;
            label.fontSizeMax = 20f;
        }

        static void Train(Transform parent, TMP_FontAsset font, CatalogDocument catalog, TMP_Text status, ProfileState profile, RecruitedHero hero, int steps, int quote)
        {
            if (quote <= 0 || hero.Level >= V1Math.LevelCap)
                return;
            string heroId = hero.Id;
            FitTrain(UiFactory.Button("GuildTrain" + steps + "_" + heroId, parent, font, "+" + steps.ToString(CultureInfo.InvariantCulture) + "\n" + quote.ToString(CultureInfo.InvariantCulture), () => TrainSteps(catalog, status, profile, heroId, steps)));
        }

        static void TrainSteps(CatalogDocument catalog, TMP_Text status, ProfileState profile, string heroId, int steps)
        {
            RecruitedHero hero = TavernBook.FindHero(profile, heroId);
            if (hero == null)
                return;
            if (hero.Level == V1Math.ClassLevel - 1 || (hero.Level == V1Math.SpecializationLevel - 1 && !string.IsNullOrEmpty(hero.ClassId)))
            {
                MenuPanels.RequestClass(catalog, status, heroId, hero.Level >= V1Math.ClassLevel);
                return;
            }

            if (TavernBook.TryTrainMany(profile, heroId, steps) > 0)
                ProfileService.Save();
            else if (status != null)
                status.text = Loc.Get("ui.tavern.poor");
            _heroId = heroId;
            ShowGuild(catalog, status);
        }

        static void Gear(RectTransform root, TMP_FontAsset font, CatalogDocument catalog, TMP_Text status, ProfileState profile)
        {
            RecruitedHero hero = Find(profile, _heroId);
            var dim = new GameObject("GearDim", typeof(RectTransform));
            dim.transform.SetParent(root, false);
            Stretch(dim.GetComponent<RectTransform>());
            dim.AddComponent<Image>().color = new Color(0.02f, 0.03f, 0.02f, 0.72f);
            RectTransform plate = Modal(root, "GearEditor");
            plate.anchorMin = new Vector2(0.06f, 0.08f);
            plate.anchorMax = new Vector2(0.94f, 0.92f);
            if (hero == null)
            {
                UiFactory.Button("GearClose", plate, font, Loc.Get("ui.common.back"), () => { _gear = false; _gearQuery = string.Empty; ShowCompany(catalog, status); });
                return;
            }

            Line(plate, font, HeroName(hero) + "  ·  " + Loc.Get("ui.slot." + _slot));
            var slots = new GameObject("GearSlots", typeof(RectTransform));
            slots.transform.SetParent(plate, false);
            var slotRow = slots.AddComponent<HorizontalLayoutGroup>();
            slotRow.spacing = 8f;
            slotRow.childControlWidth = true;
            slotRow.childControlHeight = true;
            slotRow.childForceExpandWidth = true;
            slotRow.childForceExpandHeight = true;
            var slotLayout = slots.AddComponent<LayoutElement>();
            slotLayout.minHeight = 108f;
            slotLayout.preferredHeight = 108f;
            slotLayout.flexibleWidth = 1f;
            SlotCard(slots.transform, font, catalog, status, profile, hero, "weapon");
            SlotCard(slots.transform, font, catalog, status, profile, hero, "armor");
            SlotCard(slots.transform, font, catalog, status, profile, hero, "accessory");
            GearSearch(plate, font, catalog, status);

            var shown = new List<OwnedItem>();
            if (profile.Items != null)
            {
                string needle = Fold(_gearQuery);
                for (int i = 0; i < profile.Items.Count; i++)
                {
                    OwnedItem item = profile.Items[i];
                    if (item == null || TavernBook.SlotOf(item.OfferId) != _slot)
                        continue;
                    if (!string.IsNullOrEmpty(needle) && Fold(ItemTitle(item.OfferId)).IndexOf(needle, System.StringComparison.Ordinal) < 0)
                        continue;
                    shown.Add(item);
                }

                shown.Sort((a, b) =>
                {
                    bool aFree = TavernBook.HolderOf(profile, a.Id) == null;
                    bool bFree = TavernBook.HolderOf(profile, b.Id) == null;
                    if (aFree != bFree)
                        return aFree ? -1 : 1;
                    return string.Compare(ItemTitle(a.OfferId), ItemTitle(b.OfferId), System.StringComparison.CurrentCultureIgnoreCase);
                });
            }

            ItemGrid(plate, font, catalog, status, profile, hero, shown);
            string worn = _slot == "armor" ? hero.ArmorId : _slot == "accessory" ? hero.AccessoryId : hero.WeaponId;
            var actions = new GameObject("GearActions", typeof(RectTransform));
            actions.transform.SetParent(plate, false);
            var actionRow = actions.AddComponent<HorizontalLayoutGroup>();
            actionRow.spacing = 8f;
            actionRow.childControlWidth = true;
            actionRow.childControlHeight = true;
            actionRow.childForceExpandWidth = true;
            actionRow.childForceExpandHeight = true;
            actions.AddComponent<LayoutElement>().preferredHeight = 64f;
            if (!string.IsNullOrEmpty(worn))
                UiFactory.Button("GearUnequip", actions.transform, font, Loc.Get("ui.tavern.unequip"), () =>
                {
                    if (TavernBook.TryUnequipSlot(profile, hero.Id, _slot))
                        ProfileService.Save();
                    ShowCompany(catalog, status);
                });
            UiFactory.Button("GearClose", actions.transform, font, Loc.Get("ui.common.back"), () => { _gear = false; _gearQuery = string.Empty; ShowCompany(catalog, status); });
        }

        static void GearSearch(RectTransform parent, TMP_FontAsset font, CatalogDocument catalog, TMP_Text status)
        {
            var go = new GameObject("GearSearch", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.AddComponent<Image>().color = new Color(0.08f, 0.09f, 0.08f, 1f);
            go.AddComponent<LayoutElement>().minHeight = 48f;
            var input = go.AddComponent<TMP_InputField>();
            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(go.transform, false);
            Stretch(textGo.GetComponent<RectTransform>());
            var text = textGo.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = 20f;
            text.color = Ivory;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            var pad = text.rectTransform;
            pad.offsetMin = new Vector2(12f, 4f);
            pad.offsetMax = new Vector2(-12f, -4f);
            input.textComponent = text;
            input.text = _gearQuery ?? string.Empty;
            var placeholderGo = new GameObject("Placeholder", typeof(RectTransform));
            placeholderGo.transform.SetParent(go.transform, false);
            Stretch(placeholderGo.GetComponent<RectTransform>());
            var placeholder = placeholderGo.AddComponent<TextMeshProUGUI>();
            placeholder.font = font;
            placeholder.fontSize = 20f;
            placeholder.fontStyle = FontStyles.Italic;
            placeholder.color = new Color(0.75f, 0.7f, 0.6f, 0.55f);
            placeholder.text = Loc.Get("ui.equip.search");
            placeholder.rectTransform.offsetMin = new Vector2(12f, 4f);
            placeholder.rectTransform.offsetMax = new Vector2(-12f, -4f);
            input.placeholder = placeholder;
            input.characterLimit = 24;
            input.onEndEdit.AddListener(value => { _gearQuery = value ?? string.Empty; ShowCompany(catalog, status); });
        }

        static void ItemGrid(RectTransform parent, TMP_FontAsset font, CatalogDocument catalog, TMP_Text status, ProfileState profile, RecruitedHero hero, List<OwnedItem> shown)
        {
            var hostGo = new GameObject("GearScroll", typeof(RectTransform));
            hostGo.transform.SetParent(parent, false);
            var host = hostGo.GetComponent<RectTransform>();
            var hostLayout = hostGo.AddComponent<LayoutElement>();
            hostLayout.flexibleHeight = 1f;
            hostLayout.minHeight = 280f;
            hostLayout.flexibleWidth = 1f;
            hostGo.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.25f);
            hostGo.AddComponent<RectMask2D>();
            var content = new GameObject("GearCards", typeof(RectTransform));
            content.transform.SetParent(hostGo.transform, false);
            var contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            var grid = content.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(168f, 176f);
            grid.spacing = new Vector2(10f, 10f);
            grid.padding = new RectOffset(10, 10, 10, 10);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = Screen.width < 1400 ? 4 : 6;
            grid.childAlignment = TextAnchor.UpperLeft;
            var fitter = content.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = hostGo.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.viewport = host;
            scroll.content = contentRect;
            scroll.scrollSensitivity = 30f;
            if (shown.Count == 0)
            {
                var empty = Note(content.transform, font, Loc.Get("ui.guild.none"), 18f);
                empty.alignment = TextAlignmentOptions.Center;
                return;
            }

            for (int i = 0; i < shown.Count; i++)
            {
                OwnedItem item = shown[i];
                string itemId = item.Id;
                RecruitedHero holder = TavernBook.HolderOf(profile, itemId);
                ItemTile(content.transform, font, catalog, status, profile, hero, item, holder);
            }
        }

        static void ItemTile(Transform parent, TMP_FontAsset font, CatalogDocument catalog, TMP_Text status, ProfileState profile, RecruitedHero hero, OwnedItem item, RecruitedHero holder)
        {
            bool taken = holder != null && holder.Id != hero.Id;
            bool mine = holder != null && holder.Id == hero.Id;
            var go = new GameObject("GearItem_" + item.Id, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = mine ? Selected : new Color(0.12f, 0.13f, 0.12f, 0.96f);
            Sprite card = ArtSkin.Sprite("ui", mine ? "card_selected" : "card");
            if (card != null)
            {
                image.sprite = card;
                image.type = Image.Type.Sliced;
                image.color = Color.white;
            }

            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = taken ? new Color(0.72f, 0.42f, 0.28f, 1f) : mine ? Gold : new Color(0.62f, 0.45f, 0.24f, 0.7f);
            outline.effectDistance = new Vector2(1.2f, -1.2f);
            Picture(go.transform, ArtBindings.ItemIcon(item.OfferId), 0.15f, 0.34f, 0.85f, 0.96f);
            string who = holder == null ? Loc.Get("ui.equip.free") : string.Format(CultureInfo.CurrentCulture, Loc.Get("ui.equip.worn"), HeroName(holder));
            var caption = Note(go.transform, font, ItemTitle(item.OfferId) + "\n" + who + "\n" + ShiftText(TavernBook.Shift(profile, hero, item.OfferId)), 15f);
            caption.alignment = TextAlignmentOptions.Center;
            var captionRect = caption.rectTransform;
            captionRect.anchorMin = new Vector2(0.04f, 0.02f);
            captionRect.anchorMax = new Vector2(0.96f, 0.36f);
            string itemId = item.Id;
            button.onClick.AddListener(() =>
            {
                if (taken)
                {
                    _transfer = itemId;
                    ShowCompany(catalog, status);
                    return;
                }

                if (TavernBook.TryEquip(profile, hero.Id, itemId))
                    ProfileService.Save();
                ShowCompany(catalog, status);
            });
        }

        static void SlotCard(Transform parent, TMP_FontAsset font, CatalogDocument catalog, TMP_Text status, ProfileState profile, RecruitedHero hero, string slot)
        {
            string itemId = slot == "armor" ? hero.ArmorId : slot == "accessory" ? hero.AccessoryId : hero.WeaponId;
            OwnedItem worn = TavernBook.FindItem(profile, itemId);
            string offer = worn == null ? string.Empty : worn.OfferId;
            bool selected = _slot == slot;
            var go = new GameObject("GearSlot_" + slot, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = selected ? Selected : new Color(0.1f, 0.11f, 0.1f, 0.96f);
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = selected ? Gold : new Color(0.62f, 0.45f, 0.24f, 0.75f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            go.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Picture(go.transform, SlotIcon(slot, offer), 0.04f, 0.12f, 0.34f, 0.88f);
            string name = string.IsNullOrEmpty(offer) ? Loc.Get("ui.battle.empty_slot") : ItemTitle(offer);
            var caption = Note(go.transform, font, Loc.Get("ui.slot." + slot) + "\n" + name, 16f);
            caption.alignment = TextAlignmentOptions.MidlineLeft;
            var captionRect = caption.rectTransform;
            captionRect.anchorMin = new Vector2(0.36f, 0.08f);
            captionRect.anchorMax = new Vector2(0.96f, 0.92f);
            button.onClick.AddListener(() => { _slot = slot; ShowCompany(catalog, status); });
        }

        static void ConfirmTransfer(RectTransform root, TMP_FontAsset font, CatalogDocument catalog, TMP_Text status, ProfileState profile)
        {
            RecruitedHero holder = TavernBook.HolderOf(profile, _transfer);
            RectTransform plate = Modal(root, "TransferConfirm");
            Line(plate, font, string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.equip.held"), holder == null ? string.Empty : HeroName(holder)));
            string itemId = _transfer;
            string heroId = _heroId;
            UiFactory.Button("TransferYes", plate, font, Loc.Get("ui.common.confirm"), () =>
            {
                if (TavernBook.TryTransfer(profile, heroId, itemId))
                    ProfileService.Save();
                _transfer = string.Empty;
                ShowCompany(catalog, status);
            });
            UiFactory.Button("TransferNo", plate, font, Loc.Get("ui.common.cancel"), () => { _transfer = string.Empty; ShowCompany(catalog, status); });
        }

        static void Replace(RectTransform root, TMP_FontAsset font, CatalogDocument catalog, TMP_Text status, ProfileState profile)
        {
            RectTransform plate = Modal(root, "ReplaceHero");
            Line(plate, font, Loc.Get("ui.guild.swap"));
            List<RecruitedHero> members = CompanyRoster.Members(profile);
            for (int i = 0; i < members.Count; i++)
            {
                string leaving = members[i].Id;
                UiFactory.Button("Replace_" + leaving, plate, font, HeroName(members[i]), () =>
                {
                    if (CompanyRoster.TryReplace(profile, leaving, _heroId))
                        ProfileService.Save();
                    _replace = false;
                    ShowGuild(catalog, status);
                });
            }

            UiFactory.Button("ReplaceCancel", plate, font, Loc.Get("ui.common.cancel"), () => { _replace = false; ShowGuild(catalog, status); });
        }

        static void Footer(RectTransform root, TMP_FontAsset font, CatalogDocument catalog, TMP_Text status, ProfileState profile)
        {
            RectTransform bar = Band(root, "CompanyFooter", 0f, 0f);
            bar.anchorMin = new Vector2(0f, 0f);
            bar.anchorMax = new Vector2(1f, 0.1f);
            var row = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 8f;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = true;
            row.childForceExpandHeight = true;
            string name = (_formation + 1).ToString(CultureInfo.InvariantCulture);
            UiFactory.Button("FormationCycle", bar, font, Loc.Get("ui.company.formation") + " " + name, () =>
            {
                _formation = (_formation + 1) % FormationBook.Count;
                if (profile != null)
                    LoadFormation(profile, _formation);
                ShowCompany(catalog, status);
            });
            UiFactory.Button("FormationSave_" + _formation.ToString(CultureInfo.InvariantCulture), bar, font, Loc.Get("ui.company.save"), () =>
            {
                if (profile == null)
                    return;
                FormationBook.Ensure(profile);
                var seats = new List<SavedSeat>();
                GameLaunch.LaunchPlace[] places = GameLaunch.Places;
                if (places != null)
                {
                    for (int i = 0; i < places.Length; i++)
                        seats.Add(new SavedSeat { SlotId = places[i].SlotId, Token = places[i].Token });
                }
                else
                {
                    List<RecruitedHero> members = CompanyRoster.Members(profile);
                    for (int i = 0; i < members.Count; i++)
                        seats.Add(new SavedSeat { Token = "hero:" + members[i].Id });
                }

                FormationBook.Save(profile, _formation, seats);
                ProfileService.Save();
            });
            int physical = 0;
            int magic = 0;
            int support = 0;
            int air = 0;
            List<RecruitedHero> team = CompanyRoster.Members(profile);
            for (int i = 0; i < team.Count; i++)
            {
                if (TavernBook.CanAttack(profile, team[i]))
                {
                    physical += TavernBook.PhysicalOf(profile, team[i]);
                    magic += TavernBook.MagicOf(profile, team[i]);
                    air++;
                }
                else
                    support++;
            }

            UiFactory.Label("CompanyMix", bar, font, "F " + physical.ToString(CultureInfo.InvariantCulture) + "  M " + magic.ToString(CultureInfo.InvariantCulture) + "  " + Loc.Get("ui.company.support_dps") + " " + support.ToString(CultureInfo.InvariantCulture) + "  " + Loc.Get("ui.codex.air") + " " + air.ToString(CultureInfo.InvariantCulture));
            UiFactory.Button("CompanyBack", bar, font, Loc.Get("ui.common.back"), MenuPanels.Close);
        }

        static void LoadFormation(ProfileState profile, int index)
        {
            List<SavedSeat> seats = FormationBook.Load(profile, index);
            var ids = new List<string>();
            var places = new List<GameLaunch.LaunchPlace>();
            for (int i = 0; i < seats.Count; i++)
            {
                SavedSeat seat = seats[i];
                if (seat == null || string.IsNullOrEmpty(seat.Token) || !seat.Token.StartsWith("hero:", System.StringComparison.Ordinal))
                    continue;
                string id = seat.Token.Substring(5);
                if (TavernBook.FindHero(profile, id) != null && !ids.Contains(id) && ids.Count < CompanyRoster.Cap)
                    ids.Add(id);
                if (!string.IsNullOrEmpty(seat.SlotId))
                    places.Add(new GameLaunch.LaunchPlace { SlotId = seat.SlotId, Token = seat.Token });
            }

            if (ids.Count == 0)
                return;
            profile.CompanyIds = ids;
            if (places.Count > 0)
                GameLaunch.Places = places.ToArray();
            ProfileService.Save();
        }

        static void Filters(RectTransform parent, TMP_FontAsset font, CatalogDocument catalog, TMP_Text status, ProfileState profile)
        {
            var row = new GameObject("GuildFilters", typeof(RectTransform));
            row.transform.SetParent(parent, false);
            var rect = row.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.02f, 0.74f);
            rect.anchorMax = new Vector2(0.98f, 0.9f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var layout = row.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = true;
            Search(row.transform, font, catalog, status);
            Cycle(row.transform, font, "GuildRace", string.IsNullOrEmpty(_race) ? Loc.Get("ui.guild.all") : RaceTitle(_race), () => { _race = Next(_race, TavernRules.Races); ShowGuild(catalog, status); });
            Cycle(row.transform, font, "GuildClass", string.IsNullOrEmpty(_class) ? Loc.Get("ui.guild.all_classes") : _class == "none" ? Loc.Get("ui.tavern.noclass") : ClassName(_class), () => { _class = NextClass(_class); ShowGuild(catalog, status); });
            Cycle(row.transform, font, "GuildSort", Loc.Get("ui.guild.sort_" + _sort), () =>
            {
                _sort = _sort == "level" ? "name" : _sort == "name" ? "grade" : _sort == "grade" ? "physical" : _sort == "physical" ? "magic" : _sort == "magic" ? "dps" : "level";
                ShowGuild(catalog, status);
            });
        }

        static void Search(Transform parent, TMP_FontAsset font, CatalogDocument catalog, TMP_Text status)
        {
            var go = new GameObject("GuildSearch", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.AddComponent<Image>().color = new Color(0.08f, 0.09f, 0.08f, 1f);
            var input = go.AddComponent<TMP_InputField>();
            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(go.transform, false);
            var text = textGo.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = 20f;
            text.color = Ivory;
            Stretch(textGo.GetComponent<RectTransform>());
            input.textComponent = text;
            input.text = _search ?? string.Empty;
            input.characterLimit = 24;
            input.onEndEdit.AddListener(value => { _search = value ?? string.Empty; ShowGuild(catalog, status); });
            go.AddComponent<LayoutElement>().minHeight = 48f;
        }

        static void BindBanner(RectTransform root, CatalogDocument catalog, TMP_Text status)
        {
            if (root == null)
                return;
            Transform mark = root.Find("MenuHeader/HeaderLogo");
            if (mark == null)
                return;
            Image image = mark.GetComponent<Image>();
            if (image != null)
                image.raycastTarget = true;
            Button button = mark.GetComponent<Button>();
            if (button == null)
                button = mark.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => TravelerPresence.TapBanner(catalog, status));
        }

        static void Header(RectTransform root, TMP_FontAsset font, CatalogDocument catalog, TMP_Text status, string active)
        {
            RectTransform bar = Band(root, "MenuHeader", 0.92f, 1f);
            Sprite logo = ArtSkin.Sprite("ui", "THARVOK_Logo") ?? ArtSkin.Sprite("ui", "wordmark");
            if (logo != null)
            {
                var mark = new GameObject("HeaderLogo", typeof(RectTransform));
                mark.transform.SetParent(bar, false);
                var image = mark.AddComponent<Image>();
                image.sprite = logo;
                image.preserveAspect = true;
                image.raycastTarget = false;
                var rect = mark.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0.01f, 0.1f);
                rect.anchorMax = new Vector2(0.14f, 0.9f);
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                TravelerPresence.Frame(mark);
            }

            Tab(bar, font, catalog, status, "routes", Loc.Get("ui.campaign.title"), active, () => MenuPanels.Campaign(catalog, status));
            Tab(bar, font, catalog, status, "tavern", Loc.Get("ui.menu.tavern"), active, () => MenuPanels.Tavern(catalog, status));
            Tab(bar, font, catalog, status, "company", Loc.Get("ui.menu.company"), active, () => MenuPanels.Company(catalog, status));
            Tab(bar, font, catalog, status, "guild", Loc.Get("ui.menu.guild"), active, () => MenuPanels.Guild(catalog, status));
            Tab(bar, font, catalog, status, "codex", Loc.Get("ui.menu.codex"), active, () => MenuPanels.Codex(catalog));
            Tab(bar, font, catalog, status, "settings", Loc.Get("ui.menu.settings"), active, () => MenuPanels.Settings(catalog, status));
            int purse = ProfileService.Profile == null ? 0 : ProfileService.Profile.Purse;
            int stars = ProfileService.Profile == null ? 0 : ProfileService.Profile.Stars;
            var purseGo = new GameObject("HeaderPurse", typeof(RectTransform));
            purseGo.transform.SetParent(bar, false);
            var purseRect = purseGo.GetComponent<RectTransform>();
            purseRect.anchorMin = new Vector2(0.78f, 0.1f);
            purseRect.anchorMax = new Vector2(0.99f, 0.9f);
            purseRect.offsetMin = Vector2.zero;
            purseRect.offsetMax = Vector2.zero;
            var purseText = purseGo.AddComponent<TextMeshProUGUI>();
            purseText.font = font;
            purseText.fontSize = 18f;
            purseText.color = Ivory;
            purseText.alignment = TextAlignmentOptions.MidlineRight;
            purseText.enableWordWrapping = false;
            purseText.text = string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.header.balance"), purse, stars);
            purseText.raycastTarget = true;
            var purseHit = purseGo.AddComponent<Button>();
            purseHit.transition = Selectable.Transition.None;
            purseHit.targetGraphic = purseText;
            purseHit.onClick.AddListener(() => MenuPanels.PurseTapped(catalog, status));
        }

        static void Tab(RectTransform bar, TMP_FontAsset font, CatalogDocument catalog, TMP_Text status, string id, string label, string active, UnityAction action)
        {
            Button button = UiFactory.Button("Header_" + id, bar, font, label, action);
            var rect = button.GetComponent<RectTransform>();
            int index = id == "routes" ? 0 : id == "tavern" ? 1 : id == "company" ? 2 : id == "guild" ? 3 : id == "codex" ? 4 : 5;
            rect.anchorMin = new Vector2(0.15f + index * 0.1f, 0.15f);
            rect.anchorMax = new Vector2(0.24f + index * 0.1f, 0.85f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            if (id == active)
            {
                Sprite on = ArtSkin.Sprite("ui", "tab_active");
                if (on != null)
                {
                    button.image.sprite = on;
                    button.image.type = Image.Type.Sliced;
                    button.image.color = Color.white;
                }
                else
                    button.image.color = Selected;
            }
            var layout = button.GetComponent<LayoutElement>();
            if (layout != null)
                layout.ignoreLayout = true;
        }

        static List<RecruitedHero> Filtered(ProfileState profile)
        {
            var list = new List<RecruitedHero>();
            if (profile == null || profile.Heroes == null)
                return list;
            string needle = Fold(_search);
            for (int i = 0; i < profile.Heroes.Count; i++)
            {
                RecruitedHero hero = profile.Heroes[i];
                if (hero == null)
                    continue;
                if (!string.IsNullOrEmpty(_race) && hero.RaceId != _race)
                    continue;
                if (_class == "none")
                {
                    if (!string.IsNullOrEmpty(hero.ClassId) || !string.IsNullOrEmpty(hero.SpecializationId))
                        continue;
                }
                else if (!string.IsNullOrEmpty(_class) && hero.ClassId != _class && hero.SpecializationId != _class)
                    continue;
                if (!string.IsNullOrEmpty(needle) && Fold(HeroName(hero)).IndexOf(needle, System.StringComparison.Ordinal) < 0)
                    continue;
                list.Add(hero);
            }

            _sorting = profile;
            list.Sort(Compare);
            _sorting = null;
            return list;
        }

        static ProfileState _sorting;

        static int Compare(RecruitedHero left, RecruitedHero right)
        {
            int order = 0;
            if (_sort == "name")
                order = string.Compare(HeroName(left), HeroName(right), System.StringComparison.CurrentCultureIgnoreCase);
            else if (_sort == "grade")
                order = GradeRank(right).CompareTo(GradeRank(left));
            else if (_sort == "physical")
                order = TavernRules.Aptitude(right.RaceId, true, right.PhysicalBase, right.PhysicalGrowth).CompareTo(TavernRules.Aptitude(left.RaceId, true, left.PhysicalBase, left.PhysicalGrowth));
            else if (_sort == "magic")
                order = TavernRules.Aptitude(right.RaceId, false, right.MagicBase, right.MagicGrowth).CompareTo(TavernRules.Aptitude(left.RaceId, false, left.MagicBase, left.MagicGrowth));
            else if (_sort == "dps" && _sorting != null)
                order = TavernBook.EstimatedDps(_sorting, right).CompareTo(TavernBook.EstimatedDps(_sorting, left));
            else
                order = right.Level.CompareTo(left.Level);
            return order != 0 ? order : string.CompareOrdinal(left.Id, right.Id);
        }

        static int GradeRank(RecruitedHero hero)
        {
            switch (Grade(hero))
            {
                case "S+": return 6;
                case "S": return 5;
                case "A": return 4;
                case "B": return 3;
                case "C": return 2;
                case "D": return 1;
                default: return 0;
            }
        }

        static void Stats(RectTransform parent, TMP_FontAsset font, ProfileState profile, RecruitedHero hero)
        {
            UnitSpec combat = TavernBook.BattleSpec(profile, hero);
            var gridGo = new GameObject("Stats", typeof(RectTransform));
            gridGo.transform.SetParent(parent, false);
            var grid = gridGo.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(210f, 52f);
            grid.spacing = new Vector2(8f, 6f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.childAlignment = TextAnchor.UpperLeft;
            var layout = gridGo.AddComponent<LayoutElement>();
            layout.minHeight = 172f;
            layout.preferredHeight = 172f;
            layout.flexibleWidth = 1f;
            StatCell(gridGo.transform, font, "icon_attack", Loc.Get("ui.stat.physical"), TavernBook.PhysicalOf(profile, hero).ToString(CultureInfo.CurrentCulture));
            StatCell(gridGo.transform, font, "icon_magic", Loc.Get("ui.stat.magic"), TavernBook.MagicOf(profile, hero).ToString(CultureInfo.CurrentCulture));
            StatCell(gridGo.transform, font, "icon_cooldown", Loc.Get("ui.stat.cooldown"), combat.IntervalSeconds.ToString("0.##", CultureInfo.CurrentCulture) + " s");
            StatCell(gridGo.transform, font, "icon_range", Loc.Get("ui.stat.range"), combat.RangeTiles.ToString("0.#", CultureInfo.CurrentCulture));
            string dps = TavernBook.CanAttack(profile, hero)
                ? TavernBook.EstimatedDps(profile, hero).ToString("0.#", CultureInfo.CurrentCulture)
                : Loc.Get("ui.company.support_dps");
            StatCell(gridGo.transform, font, "icon_dps", Loc.Get("ui.stat.dps"), dps);
        }

        static void StatCell(Transform parent, TMP_FontAsset font, string icon, string label, string value)
        {
            var go = new GameObject("Stat_" + icon, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.AddComponent<Image>().color = new Color(0.08f, 0.09f, 0.08f, 0.72f);
            Picture(go.transform, StatIcon(icon), 0.04f, 0.14f, 0.22f, 0.86f);
            var text = Note(go.transform, font, label + "\n" + value, 16f);
            text.alignment = TextAlignmentOptions.MidlineLeft;
            var rect = text.rectTransform;
            rect.anchorMin = new Vector2(0.26f, 0.06f);
            rect.anchorMax = new Vector2(0.96f, 0.94f);
        }

        static Sprite StatIcon(string name)
        {
            CompanyGuildArt art = CompanyGuildArt.Load();
            Sprite sprite = art == null ? null : art.Find(name);
            if (sprite != null)
                return sprite;
            if (name == "icon_attack")
                return ArtSkin.Sprite("ui", "icon_attack");
            if (name == "icon_magic")
                return ArtSkin.Sprite("ui", "icon_magic");
            if (name == "icon_range")
                return ArtSkin.Sprite("ui", "icon_range");
            if (name == "icon_cooldown")
                return ArtSkin.Sprite("ui", "icon_speed");
            return null;
        }

        static void GearRow(RectTransform parent, TMP_FontAsset font, CatalogDocument catalog, TMP_Text status, ProfileState profile, RecruitedHero hero)
        {
            var rowGo = new GameObject("WornGear", typeof(RectTransform));
            rowGo.transform.SetParent(parent, false);
            var row = rowGo.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 6f;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = true;
            row.childForceExpandHeight = true;
            var layout = rowGo.AddComponent<LayoutElement>();
            layout.minHeight = 78f;
            layout.preferredHeight = 78f;
            layout.flexibleWidth = 1f;
            WornChip(rowGo.transform, font, catalog, status, profile, hero, "weapon");
            WornChip(rowGo.transform, font, catalog, status, profile, hero, "armor");
            WornChip(rowGo.transform, font, catalog, status, profile, hero, "accessory");
        }

        static void WornChip(Transform parent, TMP_FontAsset font, CatalogDocument catalog, TMP_Text status, ProfileState profile, RecruitedHero hero, string slot)
        {
            string itemId = slot == "armor" ? hero.ArmorId : slot == "accessory" ? hero.AccessoryId : hero.WeaponId;
            OwnedItem worn = TavernBook.FindItem(profile, itemId);
            string offer = worn == null ? string.Empty : worn.OfferId;
            var go = new GameObject("Worn_" + slot, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = new Color(0.1f, 0.11f, 0.1f, 0.9f);
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            go.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Picture(go.transform, SlotIcon(slot, offer), 0.04f, 0.1f, 0.42f, 0.9f);
            string name = string.IsNullOrEmpty(offer) ? Loc.Get("ui.battle.empty_slot") : ItemTitle(offer);
            var caption = Note(go.transform, font, Loc.Get("ui.slot." + slot) + "\n" + name, 14f);
            caption.alignment = TextAlignmentOptions.MidlineLeft;
            var rect = caption.rectTransform;
            rect.anchorMin = new Vector2(0.44f, 0.06f);
            rect.anchorMax = new Vector2(0.98f, 0.94f);
            button.onClick.AddListener(() => { _gear = true; _slot = slot; ShowCompany(catalog, status); });
        }

        static void KitLine(RectTransform parent, TMP_FontAsset font, RecruitedHero hero)
        {
            ClassCard card = KitOf(hero);
            if (card == null)
            {
                Line(parent, font, Loc.Get("ui.company.ability") + ": " + Loc.Get("ui.tavern.noclass"));
                return;
            }

            string key = TavernBook.EffectKey(card.Numbers);
            int every = card.Numbers.Ability.Every;
            string when = every > 0
                ? string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.kit.every"), every)
                : card.Numbers.Ability.PulseSeconds > 0d
                    ? string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.kit.pulse"), card.Numbers.Ability.PulseSeconds.ToString("0.#", CultureInfo.InvariantCulture))
                    : Loc.Get("ui.kit.aura");
            Line(parent, font, Loc.Get("ui.company.ability") + ": " + card.Name + "\n" + Loc.Get("ui.effect." + key) + "\n" + when);
        }

        static ClassCard KitOf(RecruitedHero hero)
        {
            if (hero == null || !V1Content.IsLoaded)
                return null;
            if (!string.IsNullOrEmpty(hero.SpecializationId))
            {
                ClassCard branch = V1Content.FindClass(hero.SpecializationId);
                if (branch != null && branch.Numbers.ParentId == hero.ClassId)
                    return branch;
            }

            return string.IsNullOrEmpty(hero.ClassId) ? null : V1Content.FindClass(hero.ClassId);
        }

        static void Keep(List<RecruitedHero> visible, ProfileState profile)
        {
            for (int i = 0; i < visible.Count; i++)
            {
                if (visible[i].Id == _heroId)
                    return;
            }

            _heroId = visible.Count > 0 ? visible[0].Id : string.Empty;
        }

        static RecruitedHero Find(ProfileState profile, string heroId)
        {
            return TavernBook.FindHero(profile, heroId);
        }

        static string Next(string current, string[] values)
        {
            if (string.IsNullOrEmpty(current))
                return values.Length == 0 ? string.Empty : values[0];
            for (int i = 0; i < values.Length; i++)
            {
                if (values[i] == current)
                    return i + 1 < values.Length ? values[i + 1] : string.Empty;
            }

            return string.Empty;
        }

        static string NextClass(string current)
        {
            var ids = new List<string>();
            for (int i = 0; i < TavernRules.Classes.Length; i++)
                ids.Add(TavernRules.Classes[i]);
            if (V1Content.IsLoaded)
            {
                var branches = new List<ClassCard>();
                V1Content.CopyRank(2, branches);
                for (int i = 0; i < branches.Count; i++)
                    ids.Add(branches[i].Id);
            }

            ids.Add("none");
            return Next(current, ids.ToArray());
        }

        static string Grade(RecruitedHero hero)
        {
            return TavernRules.Quality(hero.RaceId, hero.PhysicalBase, hero.PhysicalGrowth, hero.MagicBase, hero.MagicGrowth);
        }

        static string Fold(string value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;
            string lower = value.ToLowerInvariant();
            return lower.Replace('á', 'a').Replace('é', 'e').Replace('í', 'i').Replace('ó', 'o').Replace('ú', 'u').Replace('ñ', 'n');
        }

        static string HeroName(RecruitedHero hero)
        {
            if (hero == null)
                return string.Empty;
            if (!string.IsNullOrEmpty(hero.Name))
                return hero.Name;
            string race = RaceTitle(hero.RaceId);
            return string.IsNullOrEmpty(race) ? hero.Id : race;
        }

        static void NameField(RectTransform parent, TMP_FontAsset font, CatalogDocument catalog, TMP_Text status, ProfileState profile, RecruitedHero hero, bool guild)
        {
            var go = new GameObject("HeroRename", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.AddComponent<Image>().color = new Color(0.08f, 0.09f, 0.08f, 1f);
            var layout = go.AddComponent<LayoutElement>();
            layout.minHeight = 56f;
            layout.preferredHeight = 56f;
            layout.flexibleWidth = 1f;
            var input = go.AddComponent<TMP_InputField>();
            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(go.transform, false);
            Stretch(textGo.GetComponent<RectTransform>());
            var text = textGo.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = 22f;
            text.color = Ivory;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.raycastTarget = false;
            text.rectTransform.offsetMin = new Vector2(14f, 4f);
            text.rectTransform.offsetMax = new Vector2(-14f, -4f);
            input.textComponent = text;
            input.text = hero.Name ?? string.Empty;
            input.customCaretColor = true;
            input.caretColor = Ivory;
            input.caretWidth = 2;
            input.selectionColor = new Color(0.94f, 0.76f, 0.36f, 0.35f);
            var placeholderGo = new GameObject("Placeholder", typeof(RectTransform));
            placeholderGo.transform.SetParent(go.transform, false);
            Stretch(placeholderGo.GetComponent<RectTransform>());
            var placeholder = placeholderGo.AddComponent<TextMeshProUGUI>();
            placeholder.font = font;
            placeholder.fontSize = 22f;
            placeholder.fontStyle = FontStyles.Italic;
            placeholder.color = new Color(0.78f, 0.72f, 0.58f, 0.65f);
            placeholder.raycastTarget = false;
            placeholder.text = Loc.Get("ui.hero.rename");
            placeholder.alignment = TextAlignmentOptions.MidlineLeft;
            placeholder.rectTransform.offsetMin = new Vector2(14f, 4f);
            placeholder.rectTransform.offsetMax = new Vector2(-14f, -4f);
            input.placeholder = placeholder;
            input.characterLimit = 24;
            var frame = go.AddComponent<Outline>();
            frame.effectColor = new Color(0.62f, 0.45f, 0.24f, 0.85f);
            frame.effectDistance = new Vector2(1.5f, -1.5f);
            var face = go.GetComponent<Image>();
            input.onSelect.AddListener(_ =>
            {
                face.color = new Color(0.18f, 0.15f, 0.08f, 1f);
                frame.effectColor = Gold;
                frame.effectDistance = new Vector2(2.5f, -2.5f);
                input.ActivateInputField();
            });
            input.onDeselect.AddListener(_ =>
            {
                face.color = new Color(0.08f, 0.09f, 0.08f, 1f);
                frame.effectColor = new Color(0.62f, 0.45f, 0.24f, 0.85f);
                frame.effectDistance = new Vector2(1.5f, -1.5f);
            });
            string heroId = hero.Id;
            input.onEndEdit.AddListener(value =>
            {
                if (profile != null && TavernBook.TryRename(profile, heroId, value))
                    ProfileService.Save();
                _heroId = heroId;
                if (guild)
                    ShowGuild(catalog, status);
                else
                    ShowCompany(catalog, status);
            });
        }

        static string LevelText(RecruitedHero hero)
        {
            return string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.company.level"), hero.Level);
        }

        static string ClassTitle(RecruitedHero hero)
        {
            if (hero == null || (string.IsNullOrEmpty(hero.ClassId) && string.IsNullOrEmpty(hero.SpecializationId)))
                return Loc.Get("ui.tavern.noclass");
            ClassCard card = KitOf(hero);
            if (card != null && !string.IsNullOrEmpty(card.Name))
                return card.Name;
            return ClassName(string.IsNullOrEmpty(hero.SpecializationId) ? hero.ClassId : hero.SpecializationId);
        }

        static string ClassName(string id)
        {
            string key = "ui.class." + id;
            string text = Loc.Get(key);
            return text == key ? id : text;
        }

        static string RaceTitle(string id)
        {
            if (V1Content.IsLoaded)
            {
                RaceCard card = V1Content.FindRace(id);
                if (card != null && !string.IsNullOrEmpty(card.Name))
                    return card.Name;
            }

            string key = "ui.race." + id;
            string text = Loc.Get(key);
            return text == key ? id : text;
        }

        static string ItemTitle(string offerId)
        {
            if (string.IsNullOrEmpty(offerId))
                return Loc.Get("ui.tavern.none");
            if (V1Content.IsLoaded)
            {
                ItemCard card = V1Content.FindItem(offerId);
                if (card != null && !string.IsNullOrEmpty(card.Name))
                    return card.Name;
            }

            return offerId;
        }

        static string ShiftText(GearShift shift)
        {
            var text = new StringBuilder();
            if (shift.Physical != 0)
                text.Append(" F").Append(shift.Physical > 0 ? "+" : string.Empty).Append(shift.Physical.ToString(CultureInfo.InvariantCulture));
            if (shift.Magic != 0)
                text.Append(" M").Append(shift.Magic > 0 ? "+" : string.Empty).Append(shift.Magic.ToString(CultureInfo.InvariantCulture));
            return text.Length == 0 ? "=" : text.ToString();
        }

        public static RectTransform BeginPage(CatalogDocument catalog, TMP_Text status, string active)
        {
            RectTransform root = Shell();
            Header(root, UiFactory.FindFont(), catalog, status, active);
            return root;
        }

        public static RectTransform PageBody(RectTransform root, float yMin, float yMax)
        {
            return Band(root, "PageBody", yMin, yMax);
        }

        public static void PageBack(RectTransform root, TMP_FontAsset font, string name, UnityAction action)
        {
            PageBack(root, font, name, Loc.Get("ui.common.back"), action);
        }

        public static void PageBack(RectTransform root, TMP_FontAsset font, string name, string caption, UnityAction action)
        {
            RectTransform foot = Band(root, "PageFooter", 0f, 0.09f);
            Button button = UiFactory.Button(name, foot, font, caption, action);
            RectTransform rect = button.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.78f, 0.12f);
            rect.anchorMax = new Vector2(0.98f, 0.88f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            LayoutElement layout = button.GetComponent<LayoutElement>();
            if (layout != null)
                layout.ignoreLayout = true;
        }

        static RectTransform Shell()
        {
            MenuPanels.Close();
            UiFactory.ClearSoundChipOverlays();
            Canvas canvas = UiFactory.SceneCanvas();
            var go = new GameObject("MenuOverlay", typeof(RectTransform));
            go.transform.SetParent(canvas != null ? canvas.transform : null, false);
            UiFactory.Raise(go, 30);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var image = go.AddComponent<Image>();
            image.sprite = ArtSkin.Sprite("ui", "menu_background");
            image.color = image.sprite == null ? Panel : Color.white;
            image.preserveAspect = false;
            var shade = new GameObject("Shade", typeof(RectTransform));
            shade.transform.SetParent(go.transform, false);
            Stretch(shade.GetComponent<RectTransform>());
            var shadeImage = shade.AddComponent<Image>();
            shadeImage.color = new Color(0.05f, 0.06f, 0.05f, 0.45f);
            shadeImage.raycastTarget = false;
            return rect;
        }

        static RectTransform Band(RectTransform parent, string name, float yMin, float yMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, yMin);
            rect.anchorMax = new Vector2(1f, yMax);
            rect.offsetMin = new Vector2(16f, 8f);
            rect.offsetMax = new Vector2(-16f, -8f);
            return rect;
        }

        static RectTransform Pane(RectTransform parent, string name, float xMin, float xMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(xMin, 0f);
            rect.anchorMax = new Vector2(xMax, 1f);
            rect.offsetMin = new Vector2(8f, 8f);
            rect.offsetMax = new Vector2(-8f, -8f);
            var image = go.AddComponent<Image>();
            image.color = Panel;
            ArtSkin.Panel(image);
            return rect;
        }

        static RectTransform Modal(RectTransform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.18f, 0.12f);
            rect.anchorMax = new Vector2(0.82f, 0.88f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var image = go.AddComponent<Image>();
            image.color = new Color(0.08f, 0.09f, 0.08f, 0.98f);
            ArtSkin.Panel(image);
            var column = go.AddComponent<VerticalLayoutGroup>();
            column.padding = new RectOffset(16, 16, 16, 16);
            column.spacing = 8f;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandHeight = false;
            return rect;
        }

        static void Title(RectTransform parent, TMP_FontAsset font, string title, string aside)
        {
            var text = Caption(parent, font, title + "    " + aside);
            text.font = ArtSkin.TitleFont(font);
            text.fontSize = 32f;
            text.alignment = TextAlignmentOptions.Left;
            var rect = text.rectTransform;
            rect.anchorMin = new Vector2(0.02f, 0.9f);
            rect.anchorMax = new Vector2(0.98f, 0.99f);
        }

        static void Stack(RectTransform parent)
        {
            var layout = parent.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 12, 12);
            layout.spacing = 6f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
        }

        static TMP_Text Line(Transform parent, TMP_FontAsset font, string value)
        {
            TMP_Text text = Caption(parent, font, value);
            text.alignment = TextAlignmentOptions.TopLeft;
            text.overflowMode = TextOverflowModes.Overflow;
            int lines = 1;
            if (!string.IsNullOrEmpty(value))
            {
                for (int i = 0; i < value.Length; i++)
                {
                    if (value[i] == '\n')
                        lines++;
                }
            }

            float height = 26f * lines + 10f;
            var layout = text.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = height;
            layout.preferredHeight = height;
            layout.flexibleWidth = 1f;
            return text;
        }

        static TMP_Text Caption(Transform parent, TMP_FontAsset font, string value)
        {
            var go = new GameObject("Caption", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = value;
            text.fontSize = 20f;
            text.color = Ivory;
            text.alignment = TextAlignmentOptions.BottomLeft;
            text.enableWordWrapping = true;
            text.raycastTarget = false;
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.04f, 0.02f);
            rect.anchorMax = new Vector2(0.96f, 0.42f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return text;
        }

        static Button Face(Transform parent, string name, bool selected)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = selected ? Selected : new Color(0.12f, 0.13f, 0.12f, 0.92f);
            Sprite card = ArtSkin.Sprite("ui", selected ? "card_selected" : "card");
            if (card != null)
            {
                image.sprite = card;
                image.type = Image.Type.Sliced;
                image.color = Color.white;
            }

            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = selected ? Gold : new Color(0.62f, 0.45f, 0.24f, 0.8f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            Stretch(go.GetComponent<RectTransform>());
            return button;
        }

        static void Stamp(Transform parent, Sprite sprite, float height, bool inLayout = false)
        {
            if (sprite == null)
                return;
            var go = new GameObject("Portrait", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            var element = go.AddComponent<LayoutElement>();
            var rect = go.GetComponent<RectTransform>();
            if (inLayout)
            {
                element.minHeight = 112f;
                element.preferredHeight = 128f;
                element.flexibleWidth = 1f;
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(1f, 1f);
                rect.pivot = new Vector2(0.5f, 1f);
                rect.sizeDelta = new Vector2(0f, 128f);
                return;
            }

            element.preferredHeight = 180f;
            rect.anchorMin = new Vector2(0.18f, 1f - height);
            rect.anchorMax = new Vector2(0.82f, 0.96f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        static RectTransform InspectorColumn(RectTransform pane)
        {
            var viewport = new GameObject("InspectorScroll", typeof(RectTransform));
            viewport.transform.SetParent(pane, false);
            var view = viewport.GetComponent<RectTransform>();
            view.anchorMin = Vector2.zero;
            view.anchorMax = Vector2.one;
            view.offsetMin = new Vector2(22f, 22f);
            view.offsetMax = new Vector2(-22f, -22f);
            viewport.AddComponent<RectMask2D>();
            var hit = viewport.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0.01f);
            var scroll = viewport.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 28f;
            scroll.viewport = view;

            var content = new GameObject("InspectorContent", typeof(RectTransform));
            content.transform.SetParent(viewport.transform, false);
            var contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(0f, 0f);
            var layout = content.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 4, 12);
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = content.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = contentRect;
            return contentRect;
        }

        static void Badge(Transform parent, TMP_FontAsset font, ProfileState profile, RecruitedHero hero)
        {
            string grade = Grade(hero);
            string file = grade == "S+" ? "grade_S_plus" : "grade_" + grade;
            CompanyGuildArt art = CompanyGuildArt.Load();
            Sprite sprite = art == null ? null : art.Find(file);
            if (sprite != null)
            {
                var go = new GameObject("Grade_" + hero.Id, typeof(RectTransform));
                go.transform.SetParent(parent, false);
                var image = go.AddComponent<Image>();
                image.sprite = sprite;
                image.preserveAspect = true;
                image.raycastTarget = false;
                var rect = go.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0.78f, 0.72f);
                rect.anchorMax = new Vector2(0.98f, 0.98f);
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                return;
            }

            Caption(parent, font, grade);
        }

        static void Cycle(Transform parent, TMP_FontAsset font, string name, string label, UnityAction action)
        {
            Button button = UiFactory.Button(name, parent, font, label, action);
            LayoutElement layout = button.GetComponent<LayoutElement>();
            if (layout != null)
                layout.minHeight = 48f;
        }

        static Sprite SlotIcon(string slot, string offerId)
        {
            if (!string.IsNullOrEmpty(offerId))
            {
                Sprite item = ArtBindings.ItemIcon(offerId);
                if (item != null)
                    return item;
            }

            CompanyGuildArt art = CompanyGuildArt.Load();
            if (slot == "accessory" && art != null)
                return art.Find("icon_accessory") ?? art.Find("icon_empty_slot");
            if (slot == "armor")
                return ArtSkin.Sprite("ui", "icon_armor") ?? (art == null ? null : art.Find("icon_empty_slot"));
            return ArtSkin.Sprite("ui", "icon_attack") ?? (art == null ? null : art.Find("icon_empty_slot"));
        }

        static void Picture(Transform parent, Sprite sprite, float xMin, float yMin, float xMax, float yMax)
        {
            if (sprite == null)
                return;
            var go = new GameObject("Icon", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(xMin, yMin);
            rect.anchorMax = new Vector2(xMax, yMax);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        static TMP_Text Note(Transform parent, TMP_FontAsset font, string value, float size)
        {
            var go = new GameObject("Note", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.color = Ivory;
            text.alignment = TextAlignmentOptions.BottomLeft;
            text.enableWordWrapping = true;
            text.raycastTarget = false;
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.04f, 0.02f);
            rect.anchorMax = new Vector2(0.96f, 0.42f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return text;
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
