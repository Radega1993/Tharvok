using System.Collections.Generic;
using System.Globalization;
using TMPro;
using Umbral.Application.Catalog;
using Umbral.Application.Content;
using Umbral.Application.Progression;
using Umbral.Domain.Combat;
using Umbral.Presentation.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Umbral.Presentation.Battle
{
    public sealed partial class BattleShellController
    {
        string _companyPick = string.Empty;
        void HoldAutoIfEmpty()
        {
            ProfileState profile = ProfileService.Profile;
            if (profile == null || _simulation == null || !profile.AutoAdvance)
                return;
            if (_simulation.CopyUnits().Length > 0)
                return;
            profile.AutoAdvance = false;
            ProfileService.Save();
        }

        void LiftStatus()
        {
            if (status == null || title == null)
                return;
            RectTransform rect = status.rectTransform;
            rect.SetParent(title.rectTransform.parent, false);
            rect.anchorMin = new Vector2(0.30f, 0.12f);
            rect.anchorMax = new Vector2(0.74f, 0.88f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);
            status.alignment = TextAlignmentOptions.Center;
            status.enableWordWrapping = true;
            rect.SetAsLastSibling();
        }

        void EnsureWaveStrip()
        {
            GameObject bar = GameObject.Find("BottomBar");
            if (bar == null)
                return;
            var go = new GameObject("WaveStrip", typeof(RectTransform));
            go.transform.SetParent(bar.transform, false);
            _waveStrip = go.GetComponent<RectTransform>();
            _waveStrip.anchorMin = Vector2.zero;
            _waveStrip.anchorMax = Vector2.one;
            _waveStrip.offsetMin = new Vector2(376f, 6f);
            _waveStrip.offsetMax = new Vector2(-476f, -6f);
            var column = go.AddComponent<VerticalLayoutGroup>();
            column.padding = new RectOffset(8, 8, 2, 2);
            column.spacing = 2f;
            column.childAlignment = TextAnchor.MiddleCenter;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
        }

        void RefreshWaveStrip()
        {
            if (_waveStrip == null || _simulation == null)
                return;
            bool running = _simulation.Phase == BattlePhase.Running;
            int number = running ? _simulation.CurrentWaveNumber : _simulation.NextWaveNumber;
            int key = number * 2 + (running ? 1 : 0);
            if (key == _previewKey)
                return;
            _previewKey = key;
            var trash = new List<GameObject>();
            for (int i = 0; i < _waveStrip.childCount; i++)
                trash.Add(_waveStrip.GetChild(i).gameObject);
            for (int i = 0; i < trash.Count; i++)
            {
                trash[i].transform.SetParent(null, false);
                Destroy(trash[i]);
            }
            if (number < 1)
                return;
            TMP_FontAsset font = FindFont();
            string heading = string.Format(
                CultureInfo.InvariantCulture,
                Loc.Get(running ? "ui.battle.wave_now" : "ui.battle.wave_next"),
                number.ToString(CultureInfo.InvariantCulture));
            TMP_Text titleText = ChipLabel("WaveStripTitle", _waveStrip, font, heading, 22f);
            titleText.alignment = TextAlignmentOptions.Center;
            WaveDefinition wave = FindWave(number);
            if (wave == null || wave.Groups == null)
                return;
            var rowGo = new GameObject("WaveStripRow", typeof(RectTransform));
            rowGo.transform.SetParent(_waveStrip, false);
            var rowLayout = rowGo.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 8f;
            rowLayout.childAlignment = TextAnchor.MiddleCenter;
            rowLayout.childControlWidth = false;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = false;
            rowLayout.childForceExpandHeight = true;
            var rowElement = rowGo.AddComponent<LayoutElement>();
            rowElement.minHeight = 96f;
            rowElement.preferredHeight = 104f;
            var seen = new List<string>();
            var counts = new List<int>();
            for (int i = 0; i < wave.Groups.Count; i++)
            {
                WaveGroupDefinition group = wave.Groups[i];
                if (group == null || group.Count <= 0 || string.IsNullOrEmpty(group.EnemyId))
                    continue;
                int found = seen.IndexOf(group.EnemyId);
                if (found < 0)
                {
                    seen.Add(group.EnemyId);
                    counts.Add(group.Count);
                }
                else
                    counts[found] += group.Count;
            }

            for (int i = 0; i < seen.Count; i++)
                AddFoeChip(rowGo.transform, font, seen[i], counts[i]);
        }

        void AddFoeChip(Transform row, TMP_FontAsset font, string enemyId, int count)
        {
            EnemyDefinition foe = FindFoe(enemyId);
            var chip = new GameObject("Foe_" + enemyId, typeof(RectTransform));
            chip.transform.SetParent(row, false);
            var element = chip.AddComponent<LayoutElement>();
            element.minWidth = 112f;
            element.preferredWidth = 120f;
            var column = chip.AddComponent<VerticalLayoutGroup>();
            column.spacing = 0f;
            column.childAlignment = TextAnchor.MiddleCenter;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            var imageGo = new GameObject("Sprite", typeof(RectTransform));
            imageGo.transform.SetParent(chip.transform, false);
            var image = imageGo.AddComponent<Image>();
            Sprite sprite = ArtBindings.Enemy(enemyId);
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.color = sprite == null ? new Color(0.28f, 0.24f, 0.18f, 1f) : Color.white;
            var imageElement = imageGo.AddComponent<LayoutElement>();
            imageElement.minHeight = 64f;
            imageElement.preferredHeight = 68f;
            string name = foe == null || string.IsNullOrEmpty(foe.Name) ? enemyId : foe.Name;
            string marks = string.Empty;
            if (Flies(foe))
                marks = Loc.Get("ui.battle.flies");
            if (StaysHidden(foe))
                marks = marks.Length == 0 ? Loc.Get("ui.battle.hidden") : marks + " · " + Loc.Get("ui.battle.hidden");
            string caption = count.ToString(CultureInfo.InvariantCulture) + " " + name;
            if (marks.Length > 0)
                caption += "\n" + marks;
            ChipLabel("FoeName", chip.transform, font, caption, 16f).alignment = TextAlignmentOptions.Center;
        }

        static TMP_Text ChipLabel(string name, Transform parent, TMP_FontAsset font, string value, float size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = size;
            text.color = new Color(0.93f, 0.88f, 0.74f, 1f);
            text.alignment = TextAlignmentOptions.Center;
            text.enableWordWrapping = true;
            text.raycastTarget = false;
            text.text = value;
            return text;
        }

        WaveDefinition FindWave(int number)
        {
            if (!CampaignPlan.IsLoaded || number < 1)
                return null;
            List<WaveDefinition> waves = CampaignPlan.Waves(routeId);
            if (waves == null)
                return null;
            for (int i = 0; i < waves.Count; i++)
            {
                if (waves[i] != null && waves[i].Number == number)
                    return waves[i];
            }

            return null;
        }

        static EnemyDefinition FindFoe(string enemyId)
        {
            if (!CampaignPlan.IsLoaded || string.IsNullOrEmpty(enemyId))
                return null;
            List<EnemyDefinition> foes = CampaignPlan.Enemies();
            if (foes == null)
                return null;
            for (int i = 0; i < foes.Count; i++)
            {
                if (foes[i] != null && foes[i].Id == enemyId)
                    return foes[i];
            }

            return null;
        }

        static bool Flies(EnemyDefinition foe)
        {
            if (foe == null)
                return false;
            if (foe.Air)
                return true;
            if (foe.Traits == null)
                return false;
            for (int i = 0; i < foe.Traits.Count; i++)
            {
                bool[] phase = foe.Traits[i] == null ? null : foe.Traits[i].PhaseAir;
                if (phase == null)
                    continue;
                for (int p = 0; p < phase.Length; p++)
                {
                    if (phase[p])
                        return true;
                }
            }

            return false;
        }

        static bool StaysHidden(EnemyDefinition foe)
        {
            if (foe == null || foe.Traits == null)
                return false;
            for (int i = 0; i < foe.Traits.Count; i++)
            {
                string kind = foe.Traits[i] == null ? string.Empty : foe.Traits[i].Kind;
                if (kind == "hidden" || kind == "alternatingHidden")
                    return true;
            }

            return false;
        }

        void ShowCompanyModal()
        {
            if (_simulation == null || _simulation.Phase != BattlePhase.Preparing)
                return;
            _choosing = true;
            RectTransform panel = OverlayPanel("CompanyOverlay");
            CompanyGuildScreens.FillBattleCompany(panel, ProfileService.Profile, _companyPick, PickCompany, ChangeCompany, CloseCompanyModal);
        }

        void PickCompany(string heroId)
        {
            _companyPick = heroId ?? string.Empty;
            ShowCompanyModal();
        }

        void ChangeCompany(string heroId, bool add)
        {
            ProfileState profile = ProfileService.Profile;
            if (add)
                CompanyRoster.TryAdd(profile, heroId);
            else
            {
                UndeployHero(heroId);
                CompanyRoster.TryRemove(profile, heroId);
            }

            ProfileService.Save();
            RebuildTeam();
            ShowCompanyModal();
        }

        void UndeployHero(string heroId)
        {
            if (_simulation == null || string.IsNullOrEmpty(heroId))
                return;
            string token = "hero:" + heroId;
            UnitView[] units = _simulation.CopyUnits();
            for (int i = 0; i < units.Length; i++)
            {
                if (units[i].Token != token)
                    continue;
                if (_selectedEntity == units[i].EntityId)
                    _selectedEntity = -1;
                _simulation.TrySell(units[i].EntityId);
            }
        }

        void RebuildTeam()
        {
            GameObject dockObject = GameObject.Find("TeamDock");
            if (dockObject == null)
                return;
            Transform dock = dockObject.transform;
            var trash = new List<GameObject>();
            for (int i = 0; i < dock.childCount; i++)
                trash.Add(dock.GetChild(i).gameObject);
            for (int i = 0; i < trash.Count; i++)
            {
                trash[i].transform.SetParent(null, false);
                Destroy(trash[i]);
            }

            FillTeam(dock, FindFont());
        }

        void CloseCompanyModal()
        {
            _choosing = false;
            DestroyOverlay("CompanyOverlay");
        }
    }
}
