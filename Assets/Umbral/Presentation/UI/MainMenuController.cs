using TMPro;
using Umbral.Application.Catalog;
using Umbral.Application.Save;
using Umbral.Infrastructure.UnityAdapters;
using UnityEngine;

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

            ProfileService.Boot(_catalog);
            RefreshLabels();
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
            Canvas canvas = FindAnyObjectByType<Canvas>();
            Transform parent = canvas != null ? canvas.transform : transform;
            RectTransform panel = UiFactory.Full("MenuOverlay", parent);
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

        void RefreshLabels()
        {
            if (title != null)
                title.text = Loc.Get("ui.menu.title");
            if (playLabel != null)
                playLabel.text = ProfileService.Profile != null ? Loc.Get("ui.menu.continue") : Loc.Get("ui.menu.play");
            if (companyLabel != null)
                companyLabel.text = Loc.Get("ui.menu.company");
            if (codexLabel != null)
                codexLabel.text = Loc.Get("ui.menu.codex");
            if (settingsLabel != null)
                settingsLabel.text = Loc.Get("ui.menu.settings");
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
