using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using Umbral.Application.Progression;
using Umbral.Domain.Combat;
using Umbral.Presentation.UI;
using UnityEngine;

namespace Umbral.Presentation.Battle
{
    public sealed partial class BattleShellController
    {
        readonly List<TravelerMark> _travelerMarks = new List<TravelerMark>();
        int _runeStep;
        int _brazierStep;
        bool _peakArmed;
        bool _motion;
        int _peakStreak;
        double _gateStart = -1d;
        int _packStreak;
        string _packSig = string.Empty;
        bool _packHowled;

        void BuildTravelerMarks()
        {
            if (_simulation != null)
                _gateStart = _simulation.GateHp;
            ProfileState profile = ProfileService.Profile;
            if (profile == null)
                return;
            if (routeId == "forest" && !HiddenTravelers.Has(profile, HiddenTravelers.Leaves))
            {
                AddMark("rune", 0, 0, 1.7f, 14.3f, new Color(0.12f, 0.28f, 0.14f, 0.55f), new Color(0.35f, 0.95f, 0.4f, 1f));
                AddMark("rune", 1, 0, 22.1f, 2.1f, new Color(0.12f, 0.28f, 0.14f, 0.55f), new Color(0.35f, 0.95f, 0.4f, 1f));
                AddMark("rune", 2, 0, 17.8f, 14.5f, new Color(0.12f, 0.28f, 0.14f, 0.55f), new Color(0.35f, 0.95f, 0.4f, 1f));
            }

            if (routeId == "ridge" && !HiddenTravelers.Has(profile, HiddenTravelers.Ember))
            {
                AddMark("brazier", 0, 0, 2.2f, 2.5f, new Color(0.25f, 0.12f, 0.08f, 0.45f), new Color(0.85f, 0.18f, 0.1f, 1f));
                AddMark("brazier", 1, 1, 21.6f, 13.4f, new Color(0.25f, 0.18f, 0.08f, 0.45f), new Color(0.95f, 0.75f, 0.25f, 1f));
                AddMark("brazier", 2, 2, 2.4f, 13.2f, new Color(0.1f, 0.14f, 0.22f, 0.45f), new Color(0.3f, 0.55f, 0.95f, 1f));
                AddMark("brazier", 3, 0, 21.4f, 2.4f, new Color(0.25f, 0.12f, 0.08f, 0.45f), new Color(0.85f, 0.18f, 0.1f, 1f));
                Clue(12f, 1.15f, Loc.Get("ui.traveler.ember.clue"));
            }

            if (routeId == "forest" && profile.TravelerPaw == 3 && !HiddenTravelers.Has(profile, HiddenTravelers.Shadow))
                AddMark("paw", 3, 0, 8.4f, 14.6f, new Color(0.45f, 0.32f, 0.18f, 0.5f), new Color(0.85f, 0.7f, 0.4f, 1f));
        }

        void TickTravelerMarks()
        {
            float now = Time.unscaledTime;
            for (int i = 0; i < _travelerMarks.Count; i++)
            {
                TravelerMark mark = _travelerMarks[i];
                if (mark.Renderer == null || mark.FlashUntil <= 0f || now < mark.FlashUntil || mark.Kind != "rune")
                    continue;
                mark.Renderer.color = mark.Base;
                mark.FlashUntil = 0f;
            }
        }

        void NoteTravelerEvent(BattleEvent battleEvent)
        {
            if (battleEvent.Kind == BattleEventKind.UnitPlaced || battleEvent.Kind == BattleEventKind.UnitMoved)
            {
                if (_peakArmed)
                    _motion = true;
                return;
            }

            if (battleEvent.Kind == BattleEventKind.WaveStarted)
            {
                if (!_peakArmed)
                {
                    _motion = false;
                    _peakArmed = true;
                }

                if (_packStreak == 4 && !_packHowled && SamePack())
                {
                    _packHowled = true;
                    ArtAudio.Cue("wave");
                }

                return;
            }

            if (battleEvent.Kind != BattleEventKind.WaveEnded)
                return;
            if (!int.TryParse(battleEvent.Token, NumberStyles.Integer, CultureInfo.InvariantCulture, out int wave))
                wave = 0;
            NotePeak();
            NotePack();
            NoteWarrior(wave);
        }

        bool TryTravelerTap(float x, float y)
        {
            if (_simulation == null || _simulation.Phase != BattlePhase.Preparing)
                return false;
            TravelerMark mark = null;
            float best = 0.75f;
            for (int i = 0; i < _travelerMarks.Count; i++)
            {
                TravelerMark candidate = _travelerMarks[i];
                if (candidate.Renderer == null || !candidate.Renderer.enabled)
                    continue;
                float dx = candidate.X - x;
                float dy = candidate.Y - y;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                if (distance < best)
                {
                    best = distance;
                    mark = candidate;
                }
            }

            if (mark == null)
                return false;
            if (mark.Kind == "rune")
                TapRune(mark);
            else if (mark.Kind == "brazier")
                TapBrazier(mark);
            else if (mark.Kind == "paw")
                TravelerPresence.TapPaw(3, status);
            return true;
        }

        void TapRune(TravelerMark mark)
        {
            int next = HiddenTravelers.Advance(_runeStep, mark.Index, HiddenTravelers.RuneOrder);
            bool step = next == _runeStep + 1;
            _runeStep = next;
            if (!step)
            {
                Dim("rune");
                return;
            }

            mark.Renderer.color = mark.Lit;
            mark.FlashUntil = Time.unscaledTime + 0.45f;
            if (_runeStep < HiddenTravelers.RuneOrder.Length)
                return;
            if (TravelerPresence.Arrive(HiddenTravelers.Leaves, status))
                Hide("rune");
        }

        void TapBrazier(TravelerMark mark)
        {
            int next = HiddenTravelers.Advance(_brazierStep, mark.Color, HiddenTravelers.BrazierOrder);
            bool step = next == _brazierStep + 1;
            _brazierStep = next;
            if (!step)
            {
                _brazierStep = 0;
                Dim("brazier");
                return;
            }

            mark.Renderer.color = mark.Lit;
            if (_brazierStep < HiddenTravelers.BrazierOrder.Length)
                return;
            if (TravelerPresence.Arrive(HiddenTravelers.Ember, status))
                Hide("brazier");
        }

        void NotePeak()
        {
            if (routeId != "pass" || HiddenTravelers.Has(ProfileService.Profile, HiddenTravelers.Peak))
                return;
            int company = CompanyRoster.Members(ProfileService.Profile).Count;
            bool intact = _gateStart < 0d || (_simulation != null && _simulation.GateHp >= _gateStart - 0.05d);
            _peakStreak = HiddenTravelers.AdvancePeak(_peakStreak, company, _motion, intact, true);
            _motion = false;
            if (_peakStreak < 10)
                return;
            if (!TravelerPresence.Arrive(HiddenTravelers.Peak, status))
                return;
            Sprite sprite = ArtBindings.Body("groshak");
            if (sprite == null)
                return;
            var go = new GameObject("TravelerFigure");
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 90;
            float width = sprite.bounds.size.x <= 0.01f ? 1f : sprite.bounds.size.x;
            float scale = 1.8f / width;
            go.transform.position = new Vector3(12f, 14.2f, 0f);
            go.transform.localScale = new Vector3(scale, scale, 1f);
        }

        void NotePack()
        {
            ProfileState profile = ProfileService.Profile;
            if (profile == null || HiddenTravelers.Has(profile, HiddenTravelers.Pack))
                return;
            List<RecruitedHero> members = CompanyRoster.Members(profile);
            var races = new string[members.Count];
            var company = new List<string>();
            for (int i = 0; i < members.Count; i++)
            {
                races[i] = members[i].RaceId;
                if (!string.IsNullOrEmpty(members[i].Id))
                    company.Add(members[i].Id);
            }

            company.Sort(StringComparer.Ordinal);
            string expected = string.Join("|", company);
            string deployed = DeployedHeroes();
            bool full = HiddenTravelers.DistinctCompany(races) && deployed == expected && expected.Length > 0;
            if (!full || (_packStreak > 0 && deployed != _packSig))
            {
                _packStreak = 0;
                _packSig = string.Empty;
                _packHowled = false;
                return;
            }

            _packSig = deployed;
            _packStreak++;
            if (_packStreak >= 5)
                TravelerPresence.Arrive(HiddenTravelers.Pack, status);
        }

        void NoteWarrior(int wave)
        {
            if (wave < 1 || !HiddenTravelers.WarriorReady(ProfileService.Profile, routeId, wave))
                return;
            TravelerPresence.Arrive(HiddenTravelers.Warrior, status);
        }

        bool SamePack()
        {
            return _packStreak == 4 && DeployedHeroes() == _packSig && _packSig.Length > 0;
        }

        string DeployedHeroes()
        {
            if (_simulation == null)
                return string.Empty;
            UnitView[] units = _simulation.CopyUnits();
            var ids = new List<string>();
            for (int i = 0; i < units.Length; i++)
            {
                string token = units[i].Token;
                if (string.IsNullOrEmpty(token) || !token.StartsWith("hero:", StringComparison.Ordinal))
                    continue;
                ids.Add(token.Substring(5));
            }

            ids.Sort(StringComparer.Ordinal);
            return string.Join("|", ids);
        }

        void AddMark(string kind, int index, int color, float x, float y, Color rest, Color lit)
        {
            Sprite sprite = MarkSprite();
            if (sprite == null)
                return;
            var go = new GameObject("TravelerMark_" + kind + index.ToString(CultureInfo.InvariantCulture));
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = rest;
            renderer.sortingOrder = 70;
            float width = sprite.bounds.size.x <= 0.01f ? 1f : sprite.bounds.size.x;
            float scale = 0.42f / width;
            go.transform.position = new Vector3(x, y, 0f);
            go.transform.localScale = new Vector3(scale, scale, 1f);
            _travelerMarks.Add(new TravelerMark
            {
                Kind = kind,
                Index = index,
                Color = color,
                X = x,
                Y = y,
                Renderer = renderer,
                Base = rest,
                Lit = lit
            });
        }

        void Clue(float x, float y, string text)
        {
            var host = new GameObject("TravelerClue");
            var label = host.AddComponent<TextMeshPro>();
            TMP_FontAsset font = UiFactory.FindFont();
            if (font != null)
                label.font = font;
            label.fontSize = 3.2f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(0.9f, 0.72f, 0.38f, 0.72f);
            label.text = text;
            label.rectTransform.sizeDelta = new Vector2(14f, 2.2f);
            var renderer = label.GetComponent<Renderer>();
            if (renderer != null)
                renderer.sortingOrder = 70;
            host.transform.position = new Vector3(x, y, 0f);
        }

        void Dim(string kind)
        {
            for (int i = 0; i < _travelerMarks.Count; i++)
            {
                TravelerMark mark = _travelerMarks[i];
                if (mark.Kind != kind || mark.Renderer == null)
                    continue;
                mark.Renderer.color = mark.Base;
                mark.FlashUntil = 0f;
            }
        }

        void Hide(string kind)
        {
            for (int i = 0; i < _travelerMarks.Count; i++)
            {
                TravelerMark mark = _travelerMarks[i];
                if (mark.Kind == kind && mark.Renderer != null)
                    mark.Renderer.enabled = false;
            }
        }

        Sprite MarkSprite()
        {
            if (assets == null)
                return null;
            Sprite sprite = assets.FindSprite("fx", "target");
            if (sprite != null)
                return sprite;
            return assets.FindSprite("fx", "impact_00");
        }

        sealed class TravelerMark
        {
            public string Kind;
            public int Index;
            public int Color;
            public float X;
            public float Y;
            public SpriteRenderer Renderer;
            public Color Base;
            public Color Lit;
            public float FlashUntil;
        }
    }
}
