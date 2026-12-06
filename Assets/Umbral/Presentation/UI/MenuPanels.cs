using System.Globalization;
using TMPro;
using Umbral.Application.Catalog;
using Umbral.Application.Progression;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Umbral.Presentation.UI
{
    public static class MenuPanels
    {
        public static void Close()
        {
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
            UiFactory.Label("CampaignTitle", column, font, Loc.Get("ui.campaign.title"));
            ProfileState profile = ProfileService.Profile;
            for (int i = 0; i < catalog.Routes.Count; i++)
            {
                RouteDefinition route = catalog.Routes[i];
                bool open = profile != null && CampaignBook.RouteUnlocked(route.RouteIndex, profile.CompletedRoutes);
                int medal = profile == null ? 0 : CampaignBook.MedalOf(profile, route.Id);
                string caption = open
                    ? route.Name + "\n" + string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.campaign.medal"), medal)
                    : route.Name + "\n" + Loc.Get("ui.campaign.locked");
                string routeId = route.Id;
                int index = route.RouteIndex;
                UiFactory.Button("Route_" + route.Id, column, font, caption, () => StartRoute(catalog, routeId, index, open, status));
            }

            UiFactory.Button("CampaignBack", column, font, Loc.Get("ui.common.back"), Close);
        }

        public static void Company(CatalogDocument catalog, TMP_Text status)
        {
            Transform column = Open();
            TMP_FontAsset font = UiFactory.FindFont();
            UiFactory.Label("CompanyTitle", column, font, Loc.Get("ui.company.title"));
            ProfileState profile = ProfileService.Profile;
            if (profile == null)
            {
                UiFactory.Label("CompanyEmpty", column, font, Loc.Get("ui.menu.corrupt"));
                UiFactory.Button("CompanyBack", column, font, Loc.Get("ui.common.back"), Close);
                return;
            }

            string roster = string.Join(", ", profile.Roster);
            UiFactory.Label("CompanyRoster", column, font, string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.company.roster"), roster));
            for (int i = 0; i < catalog.Units.Count; i++)
            {
                UnitDefinition unit = catalog.Units[i];
                bool unlocked = CampaignBook.UnitUnlocked(unit.UnlockAfterRoute, profile.CompletedRoutes);
                int rank = CampaignBook.RankOf(profile, unit.Id);
                bool member = profile.Roster.Contains(unit.Id);
                string caption = unit.Name + "\n" + (unlocked
                    ? string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.company.rank"), rank, member ? Loc.Get("ui.company.in") : Loc.Get("ui.company.out"))
                    : Loc.Get("ui.company.locked"));
                string id = unit.Id;
                UiFactory.Button("Company_" + unit.Id, column, font, caption, () =>
                {
                    if (!CampaignBook.TryToggleRoster(profile, catalog, id, 6))
                    {
                        if (status != null)
                            status.text = Loc.Get(unlocked ? "ui.company.full" : "ui.company.locked");
                        return;
                    }

                    ProfileService.Save();
                    Company(catalog, status);
                });
            }

            UiFactory.Button("CompanyBack", column, font, Loc.Get("ui.common.back"), Close);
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

            for (int i = 0; i < catalog.Enemies.Count; i++)
            {
                EnemyDefinition enemy = catalog.Enemies[i];
                string caption = enemy.Name + "\n" + enemy.Hp.ToString("0", CultureInfo.InvariantCulture)
                    + (enemy.Air ? "  " + Loc.Get("ui.codex.air") : string.Empty);
                UiFactory.Label("CodexEnemy_" + enemy.Id, column, font, caption);
            }

            UiFactory.Button("CodexBack", column, font, Loc.Get("ui.common.back"), Close);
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
            UiFactory.Button("ResetButton", column, font, Loc.Get("ui.settings.reset"), () => ConfirmReset(catalog, status));
            UiFactory.Button("SettingsBack", column, font, Loc.Get("ui.common.back"), Close);
        }

        static void ConfirmReset(CatalogDocument catalog, TMP_Text status)
        {
            Transform column = Open();
            TMP_FontAsset font = UiFactory.FindFont();
            UiFactory.Label("ResetTitle", column, font, Loc.Get("ui.settings.reset_confirm"));
            UiFactory.Button("ResetConfirm", column, font, Loc.Get("ui.common.confirm"), () =>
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
