using TMPro;
using Umbral.Application.Catalog;
using Umbral.Application.Content;
using Umbral.Application.Progression;
using Umbral.Application.Save;
using Umbral.Infrastructure.UnityAdapters;
using UnityEngine;
using UnityEngine.UI;

namespace Umbral.Presentation.UI
{
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text playLabel;
        [SerializeField] TMP_Text companyLabel;
        [SerializeField] TMP_Text codexLabel;
        [SerializeField] TMP_Text settingsLabel;
        [SerializeField] TMP_Text status;

        CatalogDocument _catalog;

        void Start()
        {
            if (!CatalogLoader.TryLoad(new ResourcesContentSource(), out _catalog, out string error))
            {
                if (status != null)
                    status.text = error;
                return;
            }

            V1Content.TryLoad(new ResourcesContentSource(), out _);
            var source = new ResourcesContentSource();
            if (!CampaignPlan.IsLoaded && source.TryRead("v1_waves", out string waves, out _))
                CampaignPlan.TryLoad(waves, out _);
            ProfileService.Boot(_catalog);
            RefreshLabels();
            DressSceneButtons();
            EnsureTavernButton();
            EnsureGuildButton();
            EnsureQuitButton();
            ArrangeColumns();
            ArtBackdrop.Show(title);
            ArtAudio.StartMusic();
            TravelerPresence.OnMainMenu(status);
            OfferFirstSteps();
        }

        void OfferFirstSteps()
        {
            if (!ProfileService.EnsureCreated(_catalog))
                return;
            ProfileState profile = ProfileService.Profile;
            if (profile == null)
                return;
            if (!profile.BriefingSeen)
            {
                MenuPanels.ShowBriefing(_catalog, status);
                return;
            }

            if (TavernBook.HasAttacker(profile))
                return;
            TavernBook.GrantRecruitGold(profile);
            ProfileService.Save();
            MenuPanels.Tavern(_catalog, status, true);
        }

        public void Play()
        {
            if (_catalog == null)
                return;
            if (ProfileService.Kind == ProfileLoadKind.NewerSchema)
            {
                SetStatus(Loc.Get("ui.menu.newer"));
                return;
            }

            if (ProfileService.Kind == ProfileLoadKind.Corrupt)
            {
                SetStatus(Loc.Get("ui.menu.corrupt"));
                ShowConfirmNew();
                return;
            }

            if (ProfileService.Interrupted)
            {
                SetStatus(Loc.Get("ui.menu.interrupted"));
                ProfileService.AcknowledgeInterrupt();
            }

            if (!ProfileService.EnsureCreated(_catalog))
                return;
            MenuPanels.Campaign(_catalog, status);
        }

        public void OpenTavern()
        {
            if (!Ready())
                return;
            MenuPanels.Tavern(_catalog, status);
        }

        public void OpenGuild()
        {
            if (!Ready())
                return;
            MenuPanels.Guild(_catalog, status);
        }

        public void OpenCompany()
        {
            if (!Ready())
                return;
            MenuPanels.Company(_catalog, status);
        }

        public void OpenCodex()
        {
            if (_catalog == null)
                return;
            if (ProfileService.Kind != ProfileLoadKind.Corrupt && ProfileService.Kind != ProfileLoadKind.NewerSchema)
                ProfileService.EnsureCreated(_catalog);
            MenuPanels.Codex(_catalog);
        }

        public void OpenSettings()
        {
            if (!Ready())
                return;
            MenuPanels.Settings(_catalog, status);
        }

        public void ShowPending()
        {
            SetStatus(Loc.Get("ui.menu.pending"));
        }

        void ShowConfirmNew()
        {
            MenuPanels.Close();
            Canvas canvas = UiFactory.SceneCanvas();
            Transform parent = canvas != null ? canvas.transform : transform;
            RectTransform panel = UiFactory.Full("MenuOverlay", parent);
            UiFactory.Raise(panel.gameObject, 30);
            Transform column = UiFactory.Column(panel);
            TMP_FontAsset font = UiFactory.FindFont();
            UiFactory.Label("CorruptTitle", column, font, Loc.Get("ui.menu.corrupt"));
            UiFactory.Button("ConfirmNewProfile", column, font, Loc.Get("ui.menu.confirm_new"), () =>
            {
                if (ProfileService.ConfirmNew(_catalog))
                {
                    SetStatus(Loc.Get("ui.menu.created"));
                    RefreshLabels();
                }

                MenuPanels.Close();
            });
            UiFactory.Button("CorruptBack", column, font, Loc.Get("ui.common.back"), MenuPanels.Close);
        }

        bool Ready()
        {
            if (_catalog == null)
                return false;
            if (ProfileService.Kind == ProfileLoadKind.NewerSchema)
            {
                SetStatus(Loc.Get("ui.menu.newer"));
                return false;
            }

            if (ProfileService.Kind == ProfileLoadKind.Corrupt)
            {
                SetStatus(Loc.Get("ui.menu.corrupt"));
                ShowConfirmNew();
                return false;
            }

            return ProfileService.EnsureCreated(_catalog);
        }

        void EnsureTavernButton()
        {
            if (GameObject.Find("TavernButton") != null)
                return;
            GameObject play = GameObject.Find("PlayButton");
            if (play == null || play.transform.parent == null)
                return;
            Button button = UiFactory.Button("TavernButton", play.transform.parent, UiFactory.FindFont(), Loc.Get("ui.menu.tavern"), OpenTavern);
            button.transform.SetSiblingIndex(play.transform.GetSiblingIndex() + 1);
        }

        void EnsureGuildButton()
        {
            if (GameObject.Find("GuildButton") != null)
                return;
            GameObject company = GameObject.Find("CompanyButton");
            if (company == null || company.transform.parent == null)
                return;
            Button button = UiFactory.Button("GuildButton", company.transform.parent, UiFactory.FindFont(), Loc.Get("ui.menu.guild"), OpenGuild);
            button.transform.SetSiblingIndex(company.transform.GetSiblingIndex() + 1);
            if (status != null)
            {
                LayoutElement line = status.GetComponent<LayoutElement>();
                if (line != null)
                {
                    line.minHeight = 40f;
                    line.preferredHeight = 40f;
                }
            }
        }

        void EnsureQuitButton()
        {
            if (GameObject.Find("QuitButton") != null)
                return;
            GameObject settings = GameObject.Find("SettingsButton");
            if (settings == null || settings.transform.parent == null)
                return;
            Button button = UiFactory.Button("QuitButton", settings.transform.parent, UiFactory.FindFont(), Loc.Get("ui.menu.quit"), QuitGame);
            if (status != null)
                button.transform.SetSiblingIndex(status.transform.GetSiblingIndex());
            else
                button.transform.SetAsLastSibling();
        }

        static void QuitGame()
        {
            UnityEngine.Application.Quit();
            if (!UnityEngine.Application.isEditor)
                return;
            System.Reflection.PropertyInfo playing = System.Type.GetType("UnityEditor.EditorApplication, UnityEditor")
                ?.GetProperty("isPlaying", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);
            playing?.SetValue(null, false);
        }

        void ArrangeColumns()
        {
            Transform panel = title != null ? title.transform.parent : null;
            if (panel == null)
            {
                GameObject found = GameObject.Find("MenuPanel");
                if (found == null)
                    return;
                panel = found.transform;
            }

            if (panel.Find("MenuColumns") != null)
                return;

            var panelRect = panel as RectTransform;
            float width = 1640f;
            if (panelRect != null)
            {
                var parent = panelRect.parent as RectTransform;
                float available = parent != null ? parent.rect.width : 0f;
                if (available > 400f)
                    width = Mathf.Clamp(available * 0.84f, 1100f, available - 48f);
                panelRect.sizeDelta = new Vector2(width, panelRect.sizeDelta.y);
            }

            if (title != null)
            {
                LayoutElement logo = title.GetComponent<LayoutElement>();
                if (logo != null)
                {
                    logo.minHeight = 200f;
                    logo.preferredHeight = 200f;
                }
            }

            if (status != null)
            {
                LayoutElement line = status.GetComponent<LayoutElement>();
                if (line != null)
                {
                    line.minHeight = 72f;
                    line.preferredHeight = 72f;
                }
            }

            var columnsObject = new GameObject("MenuColumns", typeof(RectTransform));
            columnsObject.transform.SetParent(panel, false);
            var columns = columnsObject.AddComponent<HorizontalLayoutGroup>();
            columns.spacing = 28f;
            columns.childAlignment = TextAnchor.UpperCenter;
            columns.childControlWidth = true;
            columns.childControlHeight = true;
            columns.childForceExpandWidth = true;
            columns.childForceExpandHeight = false;
            columnsObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            Transform left = MenuColumn("MenuColumnLeft", columnsObject.transform);
            Transform right = MenuColumn("MenuColumnRight", columnsObject.transform);
            Place(new[] { "PlayButton", "CompanyButton", "CodexButton" }, left);
            Place(new[] { "TavernButton", "GuildButton", "SettingsButton" }, right);

            float columnWidth = (width - 48f - 28f) * 0.5f;
            var quitRow = new GameObject("QuitRow", typeof(RectTransform));
            quitRow.transform.SetParent(panel, false);
            var row = quitRow.AddComponent<HorizontalLayoutGroup>();
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            row.spacing = 0f;
            Pad(quitRow.transform);
            Place(new[] { "QuitButton" }, quitRow.transform);
            Pad(quitRow.transform);
            GameObject quit = GameObject.Find("QuitButton");
            if (quit != null)
            {
                LayoutElement quitLayout = quit.GetComponent<LayoutElement>();
                if (quitLayout != null)
                {
                    quitLayout.flexibleWidth = 0f;
                    quitLayout.preferredWidth = columnWidth;
                }
            }

            if (title != null)
                title.transform.SetSiblingIndex(0);
            columnsObject.transform.SetSiblingIndex(title != null ? 1 : 0);
            quitRow.transform.SetSiblingIndex(columnsObject.transform.GetSiblingIndex() + 1);
            if (status != null)
                status.transform.SetAsLastSibling();
        }

        static Transform MenuColumn(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var layout = go.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 20f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            go.AddComponent<LayoutElement>().flexibleWidth = 1f;
            return go.transform;
        }

        static void Pad(Transform parent)
        {
            var go = new GameObject("Pad", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.AddComponent<LayoutElement>().flexibleWidth = 1f;
        }

        static void Place(string[] names, Transform parent)
        {
            for (int i = 0; i < names.Length; i++)
            {
                GameObject button = GameObject.Find(names[i]);
                if (button == null)
                    continue;
                button.transform.SetParent(parent, false);
            }
        }

        static void DressSceneButtons()
        {
            string[] names = { "PlayButton", "CompanyButton", "CodexButton", "SettingsButton" };
            for (int i = 0; i < names.Length; i++)
            {
                GameObject go = GameObject.Find(names[i]);
                if (go == null)
                    continue;
                ArtSkin.ButtonFace(go.GetComponent<Image>(), go.GetComponent<Button>());
                TMP_Text[] labels = go.GetComponentsInChildren<TMP_Text>(true);
                for (int n = 0; n < labels.Length; n++)
                    labels[n].font = ArtSkin.BodyFont(labels[n].font);
                Button button = go.GetComponent<Button>();
                if (button != null)
                    button.onClick.AddListener(ArtAudio.Click);
            }
        }

        void StampLogo()
        {
            if (title == null || title.transform.Find("BrandLogo") != null)
                return;
            Sprite logo = ArtSkin.Sprite("ui", "THARVOK_Logo") ?? ArtSkin.Sprite("ui", "wordmark");
            if (logo == null)
                return;
            title.text = string.Empty;
            LayoutElement layout = title.GetComponent<LayoutElement>();
            if (layout == null)
                layout = title.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = 168f;
            layout.preferredHeight = 168f;
            var go = new GameObject("BrandLogo", typeof(RectTransform));
            go.transform.SetParent(title.transform, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var image = go.AddComponent<Image>();
            image.sprite = logo;
            image.preserveAspect = true;
            image.raycastTarget = false;
        }

        void RefreshLabels()
        {
            StampLogo();
            if (title != null && title.transform.Find("BrandLogo") == null)
                title.text = Loc.Get("ui.menu.title");
            if (playLabel != null)
                playLabel.text = ProfileService.Profile != null ? Loc.Get("ui.menu.continue") : Loc.Get("ui.menu.play");
            if (companyLabel != null)
                companyLabel.text = Loc.Get("ui.menu.company");
            if (codexLabel != null)
                codexLabel.text = Loc.Get("ui.menu.codex");
            if (settingsLabel != null)
                settingsLabel.text = Loc.Get("ui.menu.settings");
            GameObject tavern = GameObject.Find("TavernButton");
            if (tavern != null)
            {
                TMP_Text label = tavern.GetComponentInChildren<TMP_Text>();
                if (label != null)
                    label.text = Loc.Get("ui.menu.tavern");
            }
            GameObject quit = GameObject.Find("QuitButton");
            if (quit != null)
            {
                TMP_Text quitLabel = quit.GetComponentInChildren<TMP_Text>();
                if (quitLabel != null)
                    quitLabel.text = Loc.Get("ui.menu.quit");
            }
            GameObject guild = GameObject.Find("GuildButton");
            if (guild != null)
            {
                TMP_Text guildLabel = guild.GetComponentInChildren<TMP_Text>();
                if (guildLabel != null)
                    guildLabel.text = Loc.Get("ui.menu.guild");
            }
            if (status == null)
                return;
            if (ProfileService.Kind == ProfileLoadKind.RecoveredFromBackup)
                status.text = Loc.Get("ui.menu.recovered");
            else if (ProfileService.Kind == ProfileLoadKind.NewerSchema)
                status.text = Loc.Get("ui.menu.newer");
            else if (ProfileService.Kind == ProfileLoadKind.Corrupt)
                status.text = Loc.Get("ui.menu.corrupt");
            else if (ProfileService.Interrupted)
                status.text = Loc.Get("ui.menu.interrupted");
            else
                status.text = string.Empty;
        }

        void SetStatus(string value)
        {
            if (status != null)
                status.text = value;
        }
    }
}
