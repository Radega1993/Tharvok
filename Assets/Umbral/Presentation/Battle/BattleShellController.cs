using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TMPro;
using Umbral.Application.BattleSession;
using Umbral.Application.Content;
using Umbral.Domain.Content;
using Umbral.Application.Catalog;
using Umbral.Application.Progression;
using Umbral.Domain.Progression;
using Umbral.Domain.Combat;
using Umbral.Infrastructure.UnityAdapters;
using Umbral.Presentation.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Umbral.Presentation.Battle
{
    /// <summary>
    /// Battle presentation. The simulation decides gold, health and hits. This object only presents them.
    /// The menu opens the production pass route. The three-wave fixture stays in tests.
    /// </summary>
    public sealed partial class BattleShellController : MonoBehaviour
    {
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text status;
        [SerializeField] TMP_Text backLabel;
        [SerializeField] BattleMapView map;
        [SerializeField] BattleCameraFit cameraFit;
        [SerializeField] UmbralAssetCatalog assets;
        [SerializeField] string menuScene = "MainMenu";
        [SerializeField] string routeId = "pass";

        BattleSimulation _simulation;
        BattleClock _clock;
        BattleWorldView _world;
        RectTransform _mapWindow;
        int _framedWidth;
        int _framedHeight;
        Rect _framedSafe;
        TMP_Text _gold;
        TMP_Text _gate;
        TMP_Text _wave;
        TMP_Text _pauseLabel;
        TMP_Text _speedLabel;
        TMP_Text _upgradeLabel;
        TMP_Text _sellLabel;
        TMP_Text _priorityLabel;
        TMP_Text _info;
        TMP_Text _levelLabel;
        Button _levelButton;
        TMP_Text _levelFiveLabel;
        Button _levelFiveButton;
        TMP_Text _levelUntilLabel;
        Button _levelUntilButton;
        TMP_Text _startLabel;
        Button _startButton;
        TMP_Text _autoLabel;
        TMP_Text _recallLabel;
        Button _recallButton;
        Button _companyButton;
        RectTransform _waveStrip;
        int _previewKey = int.MinValue;
        TMP_Text _repeatLabel;
        float _autoLeft;
        float _openedAt;
        bool _autoArmed;
        bool _dragging;
        bool _choosing;
        int _dragEntity = -1;
        Vector2 _dragOrigin;
        Vector2 _dragScreen;
        int _pendingKillGold;
        int _earnedGold;
        int _starsEarned;
        readonly Dictionary<string, float> _cueAt = new Dictionary<string, float>();
        AudioSource _audio;
        string _selectedUnit;
        string _placeToken;
        string _selectedHero;
        int _selectedEntity = -1;
        int _lastPointerFrame = -1;
        Vector2 _lastPointer;
        readonly List<string> _rosterIds = new List<string>();
        readonly Dictionary<string, string> _names = new Dictionary<string, string>();
        readonly Dictionary<string, int> _costs = new Dictionary<string, int>();
        readonly Dictionary<string, double> _ranges = new Dictionary<string, double>();
        readonly List<SlotSpec> _openSlots = new List<SlotSpec>();
        CatalogDocument _catalog;
        bool _settled;

        public bool CombatSimulationEnabled => _simulation != null;
        public int Gold => _simulation == null ? 0 : _simulation.Gold;
        public double GateHp => _simulation == null ? 0d : _simulation.GateHp;
        public int TickCount => _simulation == null ? 0 : _simulation.TickCount;
        public string PhaseName => _simulation == null ? string.Empty : _simulation.Phase.ToString();
        public string Digest => _simulation == null ? string.Empty : _simulation.Digest();
        public bool Paused => _simulation != null && _simulation.Paused;
        public float SelectedRange => _world == null ? 0f : _world.RangeRadius;
        public string SelectedUnit => _selectedUnit;

        void Start()
        {
            UnityEngine.Application.runInBackground = true;
            UiFactory.ClearSoundChipOverlays();
            _openedAt = Time.realtimeSinceStartup;
            if (backLabel != null)
            {
                backLabel.font = ArtSkin.BodyFont(backLabel.font);
                backLabel.text = Loc.Get("ui.battle.back");
            }

            GameObject backButtonObject = GameObject.Find("BackButton");
            if (backButtonObject != null)
            {
                ArtSkin.ButtonFace(backButtonObject.GetComponent<Image>(), backButtonObject.GetComponent<Button>());
                Button backButton = backButtonObject.GetComponent<Button>();
                if (backButton != null)
                    backButton.onClick.AddListener(ArtAudio.Click);
            }
            if (assets == null)
                assets = Resources.Load<UmbralAssetCatalog>("Umbral/UmbralAssetCatalog");
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.volume = UiMetrics.Sfx;

            if (!CatalogLoader.TryLoad(new ResourcesContentSource(), out CatalogDocument document, out string error))
            {
                ShowFailure(error);
                return;
            }

            var presence = new AssetPresence { RequireFiles = false };
            CatalogReport report = CatalogValidator.Validate(document, presence);
            if (!report.IsValid)
            {
                ShowFailure(string.Join("\n", report.Errors));
                return;
            }

            V1Content.TryLoad(new ResourcesContentSource(), out _);
            var waveSource = new ResourcesContentSource();
            if (!CampaignPlan.IsLoaded && waveSource.TryRead("v1_waves", out string waveJson, out _))
                CampaignPlan.TryLoad(waveJson, out _);
            routeId = string.IsNullOrEmpty(GameLaunch.RouteId) ? "pass" : GameLaunch.RouteId;
            ProfileService.Boot(document);
            if (ProfileService.Kind == Umbral.Application.Save.ProfileLoadKind.Corrupt
                || ProfileService.Kind == Umbral.Application.Save.ProfileLoadKind.NewerSchema)
            {
                ShowFailure(Loc.Get(ProfileService.Kind == Umbral.Application.Save.ProfileLoadKind.NewerSchema
                    ? "ui.menu.newer"
                    : "ui.menu.corrupt"));
                return;
            }

            if (!ProfileService.EnsureCreated(document))
            {
                ShowFailure(Loc.Get("ui.menu.corrupt"));
                return;
            }

            ProfileState profile = ProfileService.Profile;
            RouteDefinition route = FindRoute(document, routeId);
            bool unlocked = route != null && (CampaignPlan.IsLoaded
                ? profile.Stars >= CampaignPlan.RequiredStars(route.Id)
                : CampaignBook.RouteUnlocked(route.RouteIndex, profile.CompletedRoutes));
            if (!unlocked)
            {
                routeId = "pass";
                route = FindRoute(document, routeId);
            }

            if (route == null)
            {
                ShowFailure("Route '" + routeId + "' is missing.");
                return;
            }

            for (int i = 0; i < document.Units.Count; i++)
            {
                UnitDefinition unit = document.Units[i];
                _names[unit.Id] = unit.Name;
                _costs[unit.Id] = (int)System.Math.Round(unit.DeployCost, System.MidpointRounding.AwayFromZero);
                _ranges[unit.Id] = unit.RangeTiles;
            }

            _catalog = document;
            _rosterIds.Clear();
            for (int i = 0; i < profile.Roster.Count && _rosterIds.Count < route.MaxRoster; i++)
                _rosterIds.Add(profile.Roster[i]);
            for (int i = 0; i < _rosterIds.Count; i++)
                _costs[_rosterIds[i]] = 0;

            var ranks = new Dictionary<string, int>();
            for (int i = 0; i < _rosterIds.Count; i++)
                ranks[_rosterIds[i]] = CampaignBook.RankOf(profile, _rosterIds[i]);
            if (string.IsNullOrEmpty(GameLaunch.RunId))
                GameLaunch.Prepare(profile, route.Id);

            IList<WaveDefinition> waves = route.Waves;
            IList<EnemyDefinition> foes = null;
            if (CampaignPlan.IsLoaded && CampaignPlan.Waves(route.Id) != null)
            {
                waves = CampaignPlan.Waves(route.Id);
                foes = CampaignPlan.Enemies();
            }

            _earnedGold = 0;
            _starsEarned = 0;
            PaintedRoute painted = LoadPainted(route.Id);
            PathCourse course = painted == null ? null : new PathCourse(painted.X, painted.Y);
            SlotSpec[] pads = RouteLayout.SlotsFor(route, painted);
            _simulation = BattleCatalog.Create(
                document,
                route.Id,
                waves,
                _rosterIds,
                ranks,
                GameLaunch.Seed,
                GameLaunch.RunId,
                profile.CompletedRoutes,
                foes,
                course,
                pads);
            ProfileService.BeginRun(GameLaunch.RunId, GameLaunch.Seed);
            _simulation.SetSpeedCap(4);
            if (GameLaunch.StartWave > 1)
                _simulation.ResumeAt(GameLaunch.StartWave);
            RestorePlaces();
            HoldAutoIfEmpty();
            GameLaunch.StartWave = 1;
            GameLaunch.Places = null;
            _clock = new BattleClock();
            if (title != null)
            {
                title.font = ArtSkin.TitleFont(title.font);
                title.text = route.Name;
            }
            if (cameraFit != null)
                cameraFit.SetMap(painted == null ? route.Width : 24, painted == null ? route.Height : 16);
            if (map != null)
            {
                if (painted == null)
                    map.Build(route, assets);
                else
                    map.BuildPainted(ArtSkin.Sprite("ui", "map_" + route.Id), painted, assets);
            }

            var worldObject = new GameObject("BattleWorld");
            _world = worldObject.AddComponent<BattleWorldView>();
            _world.Bind(assets);
            _world.ReduceVfx = UiMetrics.ReduceVfx;
            BuildHud(document);
            FrameMap();
            Apply(null);
            ArtAudio.PlayRoute(route.Id);
            BuildTravelerMarks();
        }

        void Update()
        {
            if (_simulation == null)
                return;
            if (Screen.width != _framedWidth || Screen.height != _framedHeight || _framedSafe != Screen.safeArea)
                FrameMap();
            ReadKeys();
            ReadPointers();
            TickTravelerMarks();
            _clock.Advance(_simulation, Time.unscaledDeltaTime, 16);
            AdvanceAuto();
            BattleEvent[] events = _simulation.ConsumeEvents();
            for (int i = 0; i < events.Length; i++)
                PresentEvent(events[i]);
            Refresh();
            FollowDrag();
        }

        static PaintedRoute LoadPainted(string routeId)
        {
            if (!RouteLayout.IsLoaded)
            {
                var source = new ResourcesContentSource();
                if (source.TryRead("route_layouts_v1_3", out string json, out _))
                    RouteLayout.TryLoad(json, out _);
            }

            return RouteLayout.Find(routeId);
        }

        public void BackToMenu()
        {
            if (_simulation == null || _settled || _simulation.Phase == BattlePhase.Victory || _simulation.Phase == BattlePhase.Defeat)
            {
                SceneManager.LoadScene(menuScene);
                return;
            }

            ShowAbandon();
        }

        public void ConfirmAbandon()
        {
            _pendingKillGold = 0;
            Settle(RunFinish.Abandon);
        }

        public void Pump(int ticks)
        {
            if (_simulation == null)
                return;
            if (_simulation.Paused)
                _simulation.TryTogglePause();
            for (int i = 0; i < ticks && _simulation.Phase != BattlePhase.Victory && _simulation.Phase != BattlePhase.Defeat; i++)
            {
                if (_simulation.Phase == BattlePhase.Preparing && _simulation.CanStartWave)
                    _simulation.TryStartWave();
                else
                    _simulation.Tick();
                _simulation.ConsumeEvents();
            }

            Refresh();
        }

        public void SelectRoster(string unitId)
        {
            _selectedUnit = unitId;
            _placeToken = unitId;
            _selectedHero = string.Empty;
            _selectedEntity = DeployedEntity(unitId);
            if (status != null)
                status.text = string.Format(CultureInfo.InvariantCulture, Loc.Get(_selectedEntity >= 0 ? "ui.battle.selected_field" : "ui.battle.selected"), NameOf(unitId));
            Refresh();
        }

        public void SelectHero(string heroId)
        {
            ProfileState profile = ProfileService.Profile;
            RecruitedHero hero = TavernBook.FindHero(profile, heroId);
            _selectedHero = heroId;
            _selectedUnit = string.Empty;
            _placeToken = "hero:" + heroId;
            _selectedEntity = DeployedEntity(_placeToken);
            if (status != null)
                status.text = string.Format(CultureInfo.InvariantCulture, Loc.Get(_selectedEntity >= 0 ? "ui.battle.selected_field" : "ui.battle.selected"), HeroLabel(hero));
            Refresh();
        }

        public void ActivateSlot(string slotId)
        {
            if (_simulation == null)
                return;
            if (!string.IsNullOrEmpty(_selectedHero))
            {
                ProfileState profile = ProfileService.Profile;
                RecruitedHero hero = TavernBook.FindHero(profile, _selectedHero);
                if (hero == null)
                    return;
                ShowCommand(_simulation.TryPlaceHero(TavernBook.BattleSpec(profile, hero), slotId, "hero:" + _selectedHero));
                return;
            }

            if (string.IsNullOrEmpty(_selectedUnit))
                return;
            ShowCommand(_simulation.TryPlaceOwned(_selectedUnit, slotId, _placeToken));
        }

        public void LevelSelected()
        {
            if (_simulation == null || _simulation.Phase != BattlePhase.Preparing)
            {
                SetStatus(Loc.Get("ui.battle.level_wait"));
                return;
            }

            ProfileState profile = ProfileService.Profile;
            if (profile == null)
                return;
            string heroId = SelectedHeroId();
            string unitId = SelectedUnitId();
            RecruitedHero hero = TavernBook.FindHero(profile, heroId);
            if (hero == null && string.IsNullOrEmpty(unitId))
            {
                SetStatus(Loc.Get("ui.battle.level_place"));
                return;
            }

            int level = hero != null ? hero.Level : TavernBook.LevelOf(profile, unitId);
            if (level >= V1Math.LevelCap)
            {
                SetStatus(Loc.Get("ui.battle.level_max"));
                return;
            }

            bool spec = level == V1Math.SpecializationLevel - 1 && (hero != null ? !string.IsNullOrEmpty(hero.ClassId) : !string.IsNullOrEmpty(TavernBook.ClassIdOf(profile, unitId)));
            if (level == V1Math.ClassLevel - 1 || spec)
            {
                OpenChoice(heroId, unitId, spec);
                return;
            }

            LevelBy(1);
        }

        public void LevelFive()
        {
            LevelBy(5);
        }

        public void LevelUntil()
        {
            ProfileState profile = ProfileService.Profile;
            if (profile == null)
                return;
            string heroId = SelectedHeroId();
            string unitId = SelectedUnitId();
            RecruitedHero hero = TavernBook.FindHero(profile, heroId);
            int level = hero != null ? hero.Level : TavernBook.LevelOf(profile, unitId);
            string classId = hero != null ? hero.ClassId : TavernBook.ClassIdOf(profile, unitId);
            bool specialized = hero != null
                ? !string.IsNullOrEmpty(hero.SpecializationId)
                : !string.IsNullOrEmpty(TavernBook.SpecializationIdOf(profile, unitId));
            LevelBy(TavernBook.StepsBeforeChoice(level, classId, specialized));
        }

        void LevelBy(int steps)
        {
            if (steps < 1)
                return;
            if (_simulation == null || _simulation.Phase != BattlePhase.Preparing)
            {
                SetStatus(Loc.Get("ui.battle.level_wait"));
                return;
            }

            ProfileState profile = ProfileService.Profile;
            if (profile == null)
                return;
            string heroId = SelectedHeroId();
            string unitId = SelectedUnitId();
            RecruitedHero hero = TavernBook.FindHero(profile, heroId);
            if (hero == null && string.IsNullOrEmpty(unitId))
            {
                SetStatus(Loc.Get("ui.battle.level_place"));
                return;
            }

            int level = hero != null ? hero.Level : TavernBook.LevelOf(profile, unitId);
            if (level >= V1Math.LevelCap)
            {
                SetStatus(Loc.Get("ui.battle.level_max"));
                return;
            }

            string classId = hero != null ? hero.ClassId : TavernBook.ClassIdOf(profile, unitId);
            bool spec = level == V1Math.SpecializationLevel - 1 && !string.IsNullOrEmpty(classId);
            if (level == V1Math.ClassLevel - 1 || spec)
            {
                OpenChoice(heroId, unitId, spec);
                return;
            }

            bool trained = hero != null
                ? TavernBook.TryTrainMany(profile, hero.Id, steps) > 0
                : TavernBook.TryTrainUnitMany(profile, unitId, steps) > 0;
            if (!trained)
            {
                SetStatus(Loc.Get("ui.tavern.poor"));
                return;
            }

            ProfileService.Save();
            ApplyLevel(heroId, unitId);
            Refresh();
        }

        public void PointerDown(Vector2 screen, int pointerId)
        {
            if (_simulation == null || cameraFit == null)
                return;
            if (Time.frameCount == _lastPointerFrame && (screen - _lastPointer).sqrMagnitude < 4f)
                return;
            _lastPointerFrame = Time.frameCount;
            _lastPointer = screen;
            if (IsOverUi(screen))
                return;

            Camera camera = cameraFit.GetComponent<Camera>();
            Vector3 world = camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 10f));
            if (TryTravelerTap(world.x, world.y))
                return;
            UnitView[] units = _simulation.CopyUnits();
            for (int i = 0; i < units.Length; i++)
            {
                float dx = (float)units[i].WorldX - world.x;
                float dy = (float)units[i].WorldY - world.y;
                if (dx * dx + dy * dy <= 0.45f)
                {
                    _selectedEntity = units[i].EntityId;
                    _selectedUnit = null;
                    Refresh();
                    return;
                }
            }

            SlotSpec[] slots = _simulation.Slots;
            string best = null;
            float bestDistance = 0.55f;
            for (int i = 0; i < slots.Length; i++)
            {
                float dx = (float)slots[i].X + 0.5f - world.x;
                float dy = (float)slots[i].Y + 0.5f - world.y;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = slots[i].Id;
                }
            }

            if (best != null)
                ActivateSlot(best);
        }

        public void StartWave()
        {
            if (_simulation == null)
                return;
            ShowCommand(_simulation.TryStartWave());
        }

        public void TogglePause()
        {
            if (_simulation == null)
                return;
            ShowCommand(_simulation.TryTogglePause());
        }

        public void ToggleAuto()
        {
            if (ProfileService.Profile == null)
                return;
            ProfileService.Profile.AutoAdvance = !ProfileService.Profile.AutoAdvance;
            if (!ProfileService.Profile.AutoAdvance)
                _autoLeft = 0f;
            ProfileService.Save();
            if (_autoLabel != null)
                _autoLabel.text = Loc.Get(ProfileService.Profile.AutoAdvance ? "ui.battle.stop" : "ui.battle.auto");
        }

        public void ToggleRepeat()
        {
            ProfileState profile = ProfileService.Profile;
            if (profile == null)
                return;
            profile.AutoRepeat = (RepeatMode() + 1) % 3;
            ProfileService.Save();
            Refresh();
        }

        int RepeatMode()
        {
            ProfileState profile = ProfileService.Profile;
            if (profile == null || profile.AutoRepeat < 0 || profile.AutoRepeat > 2)
                return 0;
            return profile.AutoRepeat;
        }

        void RestartRun(int mode)
        {
            RememberPlaces();
            GameLaunch.Prepare(ProfileService.Profile, routeId);
            GameLaunch.StartWave = mode == 1 ? ResumeWave() : 1;
            SceneManager.LoadScene(gameObject.scene.name);
        }

        int ResumeWave()
        {
            ProfileState profile = ProfileService.Profile;
            if (profile == null || profile.CampaignClears == null || string.IsNullOrEmpty(routeId))
                return 1;
            string prefix = routeId + ":";
            int best = 0;
            for (int i = 0; i < profile.CampaignClears.Count; i++)
            {
                string key = profile.CampaignClears[i];
                if (string.IsNullOrEmpty(key) || !key.StartsWith(prefix, System.StringComparison.Ordinal))
                    continue;
                if (!int.TryParse(key.Substring(prefix.Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out int wave))
                    continue;
                if (!CampaignPlan.IsCheckpoint(routeId, wave) || wave <= best)
                    continue;
                best = wave;
            }

            return best < 1 ? 1 : best + 1;
        }

        void RememberPlaces()
        {
            if (_simulation == null)
            {
                GameLaunch.Places = null;
                return;
            }

            UnitView[] units = _simulation.CopyUnits();
            var places = new GameLaunch.LaunchPlace[units.Length];
            for (int i = 0; i < units.Length; i++)
            {
                places[i] = new GameLaunch.LaunchPlace
                {
                    Token = units[i].Token,
                    UnitId = units[i].UnitId,
                    SlotId = units[i].SlotId
                };
            }

            GameLaunch.Places = places;
        }

        void RestorePlaces()
        {
            GameLaunch.LaunchPlace[] places = GameLaunch.Places;
            if (places == null || _simulation == null)
                return;
            ProfileState profile = ProfileService.Profile;
            for (int i = 0; i < places.Length; i++)
            {
                string token = places[i].Token;
                string slot = places[i].SlotId;
                if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(slot))
                    continue;
                if (token.StartsWith("hero:", System.StringComparison.Ordinal))
                {
                    RecruitedHero hero = TavernBook.FindHero(profile, token.Substring(5));
                    if (hero != null)
                        _simulation.TryPlaceHero(TavernBook.BattleSpec(profile, hero), slot, token);
                    continue;
                }

                _simulation.TryPlaceOwned(string.IsNullOrEmpty(places[i].UnitId) ? token : places[i].UnitId, slot, token);
            }
        }

        public void ToggleSpeed()
        {
            if (_simulation == null)
                return;
            int cap = _simulation.SpeedCap < 1 ? 1 : _simulation.SpeedCap;
            int next = _simulation.Speed >= cap ? 1 : _simulation.Speed + 1;
            ShowCommand(_simulation.TrySetSpeed(next));
        }

        public void UpgradeSelected()
        {
            if (_simulation == null || _selectedEntity < 0)
                return;
            ShowCommand(_simulation.TryUpgrade(_selectedEntity));
        }

        public void SellSelected()
        {
            if (_simulation == null || _selectedEntity < 0)
                return;
            CommandResult result = _simulation.TrySell(_selectedEntity);
            if (result.Accepted)
                _selectedEntity = -1;
            ShowCommand(result);
        }

        public void CyclePriority()
        {
            if (_simulation == null || _selectedEntity < 0)
                return;
            UnitView[] units = _simulation.CopyUnits();
            TargetPriority current = TargetPriority.First;
            for (int i = 0; i < units.Length; i++)
            {
                if (units[i].EntityId == _selectedEntity)
                    current = units[i].Priority;
            }

            TargetPriority next = current == TargetPriority.Elite ? TargetPriority.First : current + 1;
            ShowCommand(_simulation.TrySetPriority(_selectedEntity, next));
        }

        void ShowCommand(CommandResult result)
        {
            if (result == null)
                return;
            for (int i = 0; i < result.Events.Length; i++)
                PresentEvent(result.Events[i]);
            if (!result.Accepted)
                SetStatus(Reason(result.Reason));
            else if (result.Events.Length > 0 && result.Events[0].Kind == BattleEventKind.UnitPlaced)
                SetStatus(string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.battle.placed"), ProfileService.Profile == null ? 0 : ProfileService.Profile.Purse));
            Refresh();
        }

        void PresentEvent(BattleEvent battleEvent)
        {
            if (battleEvent.Kind == BattleEventKind.Killed)
                NoteKill(battleEvent.Amount);
            NoteTravelerEvent(battleEvent);
            if (battleEvent.Kind == BattleEventKind.WaveEnded)
            {
                CreditWave(battleEvent.Token, battleEvent.Amount);
            }

            if (battleEvent.Kind == BattleEventKind.RunEnded && battleEvent.Token == BattlePhase.Defeat.ToString())
                CreditDefeat();
            if (battleEvent.Kind == BattleEventKind.Attacked && _world != null && !UiMetrics.ReduceVfx)
                _world.PlayAttack(battleEvent, StyleOf(battleEvent));
            if (battleEvent.Kind == BattleEventKind.Ability && _world != null && !UiMetrics.ReduceVfx && battleEvent.Token == "pulse")
                _world.PlayMark((float)battleEvent.X, (float)battleEvent.Y, battleEvent.Amount > 0.2d ? "slow" : "aura");
            if (battleEvent.Kind == BattleEventKind.Damaged && _world != null)
            {
                _world.FlashEnemy(battleEvent.EntityId);
                _world.FloatDamage(battleEvent.X, battleEvent.Y, battleEvent.Amount, battleEvent.Token);
                if (!UiMetrics.ReduceVfx)
                    MarkHit(battleEvent);
            }
#if UNITY_ANDROID || UNITY_IOS
            if (battleEvent.Kind == BattleEventKind.UnitPlaced && UiMetrics.Vibration)
                Handheld.Vibrate();
#endif
            if (_audio == null || assets == null)
                return;
            string cue = null;
            if (battleEvent.Kind == BattleEventKind.UnitPlaced)
                cue = "place";
            else if (battleEvent.Kind == BattleEventKind.UnitUpgraded)
                cue = "upgrade";
            else if (battleEvent.Kind == BattleEventKind.Attacked)
                cue = "hit";
            else if (battleEvent.Kind == BattleEventKind.Killed)
                cue = "kill";
            else if (battleEvent.Kind == BattleEventKind.Leaked)
                cue = "sfx_gate_leak";
            else if (battleEvent.Kind == BattleEventKind.WaveStarted)
                cue = WaveCue(battleEvent.Token);
            else if (battleEvent.Kind == BattleEventKind.RunEnded)
                cue = battleEvent.Token == BattlePhase.Victory.ToString() ? "victory" : "defeat";
            if (cue == null || !CueAllowed(cue))
                return;
            AudioClip clip = assets.FindAudio(cue);
            if (clip == null && (cue == "sfx_boss_warning" || cue == "sfx_miniboss_warning"))
                clip = assets.FindAudio("wave");
            if (clip != null)
            {
                _audio.volume = UiMetrics.Sfx;
                _audio.PlayOneShot(clip);
            }
        }

        string WaveCue(string token)
        {
            if (!int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out int wave))
                return "wave";
            string threat = CampaignPlan.Threat(routeId, wave);
            if (threat == "boss")
                return "sfx_boss_warning";
            if (threat == "mini")
                return "sfx_miniboss_warning";
            return "wave";
        }

        bool CueAllowed(string cue)
        {
            if (string.IsNullOrEmpty(cue) || !cue.StartsWith("sfx_", System.StringComparison.Ordinal))
                return true;
            float gap = UiMetrics.ReduceVfx ? 1f : 0.2f;
            float now = Time.unscaledTime;
            if (_cueAt.TryGetValue(cue, out float last) && now - last < gap)
                return false;
            _cueAt[cue] = now;
            return true;
        }

        void NoteKill(double amount)
        {
            if (amount <= 0d || ProfileService.Profile == null)
                return;
            int paid = (int)Math.Round(amount, MidpointRounding.AwayFromZero);
            if (paid <= 0)
                return;
            ProfileService.Profile.Purse += paid;
            _earnedGold += paid;
            ProfileService.Save();
        }

        void CreditWave(string token, double clearGold)
        {
            if (ProfileService.Profile == null || !int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out int wave))
                return;
            if (clearGold < 0d)
                clearGold = 0d;
            _pendingKillGold = 0;
            string key = routeId + ":" + wave.ToString(CultureInfo.InvariantCulture);
            if (CampaignPlan.GrantsStar(routeId, wave))
            {
                if (ProfileService.Profile.CampaignClears == null)
                    ProfileService.Profile.CampaignClears = new List<string>();
                if (!ProfileService.Profile.CampaignClears.Contains(key))
                {
                    ProfileService.Profile.CampaignClears.Add(key);
                    ProfileService.Profile.Stars++;
                    _starsEarned++;
                }
            }
            else if (CampaignPlan.IsCheckpoint(routeId, wave))
            {
                if (ProfileService.Profile.CampaignClears == null)
                    ProfileService.Profile.CampaignClears = new List<string>();
                if (!ProfileService.Profile.CampaignClears.Contains(key))
                    ProfileService.Profile.CampaignClears.Add(key);
            }

            ProfileService.Save();
        }

        void CreditDefeat()
        {
            if (ProfileService.Profile == null || _pendingKillGold <= 0)
                return;
            ProfileService.Profile.Purse += _pendingKillGold;
            _earnedGold += _pendingKillGold;
            _pendingKillGold = 0;
            ProfileService.Save();
        }

        void Refresh()
        {
            if (_simulation == null)
                return;
            int purse = ProfileService.Profile == null ? 0 : ProfileService.Profile.Purse;
            if (_gold != null)
            {
                _gold.text = string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.battle.gold"), purse);
                int rate = FarmPolicy.GoldPerMinute(_earnedGold, Time.realtimeSinceStartup - _openedAt);
                if (rate > 0)
                    _gold.text += " · " + rate.ToString(CultureInfo.InvariantCulture) + Loc.Get("ui.battle.per_minute");
            }
            SyncLevels();
            RefreshTeamLabels();
            if (_autoLabel != null)
            {
                bool counting = ProfileService.Profile != null && ProfileService.Profile.AutoAdvance && _autoLeft > 0f && _simulation.CanStartWave;
                _autoLabel.text = counting
                    ? string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.battle.auto_in"), Mathf.CeilToInt(_autoLeft))
                    : Loc.Get(ProfileService.Profile != null && ProfileService.Profile.AutoAdvance ? "ui.battle.stop" : "ui.battle.auto");
            }
            if (_gate != null)
                _gate.text = string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.battle.gate"), Whole(_simulation.GateHp));
            if (_wave != null)
            {
                int shown = _simulation.CurrentWaveNumber == 0 ? _simulation.NextWaveNumber : _simulation.CurrentWaveNumber;
                string number = shown == 0 ? "—" : shown.ToString(CultureInfo.InvariantCulture);
                _wave.text = string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.battle.wave"), number, _simulation.WaveCount);
                if (_simulation.CanStartWave)
                    _wave.text += WavePreview(shown);
            }

            if (_pauseLabel != null)
                _pauseLabel.text = Loc.Get(_simulation.Paused ? "ui.battle.resume" : "ui.battle.pause");
            if (_speedLabel != null)
                _speedLabel.text = string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.battle.speed"), _simulation.Speed);
            if (_startButton != null)
                _startButton.interactable = _simulation.CanStartWave;
            if (_startLabel != null)
                _startLabel.text = WavePreview();
            if (_repeatLabel != null)
                _repeatLabel.text = string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.battle.repeat"), Loc.Get("ui.settings.repeat." + RepeatMode().ToString(CultureInfo.InvariantCulture)));
            bool preparing = _simulation.Phase == BattlePhase.Preparing;
            if (_recallButton != null)
                _recallButton.interactable = preparing && _selectedEntity >= 0;
            if (_companyButton != null)
                _companyButton.interactable = preparing;
            RefreshWaveStrip();

            UnitView[] units = _simulation.CopyUnits();
            EnemyView[] enemies = _simulation.CopyEnemies();
            if (_world != null)
            {
                _world.SyncUnits(units);
                _world.SyncEnemies(enemies);
                RefreshRange(units);
            }

            RefreshDetail(units);
            if (_simulation.Phase == BattlePhase.Victory)
            {
                SetStatus(Loc.Get("ui.battle.victory"));
                Settle(RunFinish.Victory);
            }
            else if (_simulation.Phase == BattlePhase.Defeat)
            {
                SetStatus(Loc.Get("ui.battle.defeat"));
                Settle(RunFinish.Defeat);
            }
        }

        void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus || _simulation == null || _settled)
                return;
            ProfileService.Save();
        }

        void Settle(RunFinish finish)
        {
            if (_settled || _simulation == null || _catalog == null)
                return;
            _settled = true;
            RouteDefinition route = FindRoute(_catalog, routeId);
            bool running = finish == RunFinish.Defeat || finish == RunFinish.Abandon && _simulation.Phase == BattlePhase.Running;
            if (finish == RunFinish.Abandon && _simulation.Phase == BattlePhase.Preparing)
                running = false;
            var outcome = new RunOutcome
            {
                RunId = string.IsNullOrEmpty(GameLaunch.RunId) ? _simulation.RunId : GameLaunch.RunId,
                RouteId = routeId,
                RouteIndex = route == null ? 0 : route.RouteIndex,
                Finish = finish,
                CompletedWaves = CampaignBook.CompletedWaveCount(
                    finish == RunFinish.Victory,
                    running || finish == RunFinish.Defeat,
                    _simulation.CurrentWaveNumber,
                    _simulation.WaveCount),
                WaveReached = finish == RunFinish.Victory ? _simulation.WaveCount : _simulation.CurrentWaveNumber,
                Kills = _simulation.Kills,
                Leaks = _simulation.Leaks,
                GateHp = _simulation.GateHp
            };
            if (finish == RunFinish.Victory)
                outcome.CompletedWaves = _simulation.WaveCount;
            SettlementReport report = ProfileService.Settle(outcome, _catalog);
            GameLaunch.RunId = string.Empty;
            ShowResult(outcome, report);
        }

        void ShowAbandon()
        {
            if (UiFactory.SceneCanvas() == null)
                return;
            Transform column = OverlayColumn("AbandonOverlay", false);
            TMP_FontAsset font = UiFactory.FindFont();
            UiFactory.Label("AbandonBody", column, font, Loc.Get("ui.battle.abandon_body"));
            UiFactory.Button("AbandonConfirm", column, font, Loc.Get("ui.common.confirm"), ConfirmAbandon);
            UiFactory.Button("AbandonCancel", column, font, Loc.Get("ui.common.cancel"), () => DestroyOverlay("AbandonOverlay"));
        }

        string WavePreview(int number)
        {
            if (!CampaignPlan.IsLoaded || number < 1)
                return string.Empty;
            List<WaveDefinition> waves = CampaignPlan.Waves(routeId);
            WaveDefinition wave = null;
            for (int i = 0; i < waves.Count; i++)
            {
                if (waves[i].Number == number)
                    wave = waves[i];
            }

            if (wave == null || wave.Groups == null || wave.Groups.Count == 0)
                return string.Empty;
            var text = new StringBuilder();
            for (int i = 0; i < wave.Groups.Count && i < 4; i++)
            {
                WaveGroupDefinition group = wave.Groups[i];
                if (i > 0)
                    text.Append(" · ");
                text.Append(group.Count.ToString(CultureInfo.InvariantCulture)).Append(' ').Append(group.EnemyId);
            }

            if (BlindToAir(wave))
                text.Append("\n").Append(Loc.Get("ui.battle.blind_air"));
            return "\n" + text;
        }

        bool BlindToAir(WaveDefinition wave)
        {
            if (_simulation == null || wave == null || wave.Groups == null)
                return false;
            bool air = false;
            List<EnemyDefinition> foes = CampaignPlan.IsLoaded ? CampaignPlan.Enemies() : null;
            for (int i = 0; i < wave.Groups.Count && !air; i++)
            {
                string id = wave.Groups[i].EnemyId;
                if (foes == null)
                    continue;
                for (int f = 0; f < foes.Count; f++)
                {
                    if (foes[f].Id == id && foes[f].Air)
                        air = true;
                }
            }

            if (!air)
                return false;
            UnitView[] units = _simulation.CopyUnits();
            for (int i = 0; i < units.Length; i++)
            {
                if (!units[i].TargetsAir)
                    return true;
            }

            return false;
        }

        void ShowResult(RunOutcome outcome, SettlementReport report)
        {
            DestroyOverlay("AbandonOverlay");
            Transform column = OverlayColumn("ResultOverlay", false);
            TMP_FontAsset font = UiFactory.FindFont();
            string title = outcome.Finish == RunFinish.Victory
                ? Loc.Get("ui.result.victory")
                : outcome.Finish == RunFinish.Defeat ? Loc.Get("ui.result.defeat") : Loc.Get("ui.result.abandon");
            Image plate = column.GetComponent<Image>();
            if (plate != null)
            {
                plate.sprite = null;
                plate.color = new Color(0.05f, 0.045f, 0.035f, 1f);
            }

            UiFactory.Label("ResultTitle", column, font, title);
            UiFactory.Label("ResultSummary", column, font, string.Format(
                CultureInfo.InvariantCulture,
                Loc.Get("ui.result.summary"),
                outcome.CompletedWaves,
                outcome.Kills,
                outcome.Leaks,
                Whole(outcome.GateHp)));
            int purse = ProfileService.Profile == null ? 0 : ProfileService.Profile.Purse;
            int stars = ProfileService.Profile == null ? 0 : ProfileService.Profile.Stars;
            UiFactory.Label("ResultGold", column, font, string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.result.gold"), _earnedGold));
            double elapsed = Time.realtimeSinceStartup - _openedAt;
            UiFactory.Label("ResultRate", column, font, string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.result.rate"), FarmPolicy.GoldPerMinute(_earnedGold, elapsed)));
            if (ProfileService.Profile != null)
            {
                FarmPolicy.Remember(ProfileService.Profile, routeId, outcome.WaveReached, _earnedGold, outcome.Finish.ToString().ToLowerInvariant());
                ProfileService.Save();
            }
            UiFactory.Label("ResultPurse", column, font, string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.result.purse"), purse));
            UiFactory.Label("ResultStars", column, font, string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.result.stars"), _starsEarned, stars));
            if (_simulation != null)
            {
                UnitView[] deployed = _simulation.CopyUnits();
                for (int i = 0; i < deployed.Length; i++)
                {
                    if (deployed[i].DamageDone <= 0d && deployed[i].Kills <= 0)
                        continue;
                    UiFactory.Label("ResultBlow_" + deployed[i].EntityId, column, font, string.Format(
                        CultureInfo.InvariantCulture,
                        Loc.Get("ui.result.blows"),
                        deployed[i].UnitId,
                        deployed[i].DamageDone.ToString("0.#", CultureInfo.InvariantCulture),
                        deployed[i].Kills));
                }
            }

            bool farmStop = FarmPolicy.Stop(ProfileService.Profile, outcome.Finish == RunFinish.Defeat, purse, Time.realtimeSinceStartup - _openedAt);
            if (farmStop && ProfileService.Profile != null)
                ProfileService.Save();
            if (outcome.Finish == RunFinish.Defeat && RepeatMode() != 0 && !farmStop)
            {
                RestartRun(RepeatMode());
                return;
            }

            if (report != null && report.Duplicate)
                UiFactory.Label("ResultDuplicate", column, font, Loc.Get("ui.result.duplicate"));
            if (outcome.Finish == RunFinish.Defeat)
            {
                int fallenWave = outcome.WaveReached;
                UiFactory.Button("ResultCheckpoint", column, font, Loc.Get("ui.traveler.checkpoint"), () =>
                {
                    HiddenTravelers.NoteCheckpoint(ProfileService.Profile, routeId, fallenWave);
                    ProfileService.Save();
                    RestartRun(1);
                });
            }
            UiFactory.Button("ResultRepeat", column, font, Loc.Get("ui.result.repeat"), () =>
            {
                GameLaunch.Prepare(ProfileService.Profile, routeId);
                SceneManager.LoadScene(gameObject.scene.name);
            });
            UiFactory.Button("ResultContinue", column, font, Loc.Get("ui.result.continue"), () => SceneManager.LoadScene(menuScene));
        }

        RectTransform OverlayPanel(string name)
        {
            DestroyOverlay(name);
            UiFactory.ClearSoundChipOverlays();
            Canvas canvas = UiFactory.SceneCanvas();
            RectTransform panel = UiFactory.Full(name, canvas != null ? canvas.transform : transform);
            UiFactory.Raise(panel.gameObject, 60);
            return panel;
        }

        Transform OverlayColumn(string name, bool scroll)
        {
            RectTransform panel = OverlayPanel(name);
            return scroll ? UiFactory.Column(panel) : UiFactory.Stack(panel);
        }

        static void DestroyOverlay(string name)
        {
            GameObject existing = GameObject.Find(name);
            if (existing == null)
                return;
            existing.SetActive(false);
            Destroy(existing);
        }

        void RefreshRange(UnitView[] units)
        {
            _openSlots.Clear();
            SlotSpec[] slots = _simulation.Slots;
            bool placingHero = !string.IsNullOrEmpty(_selectedHero);
            bool placingUnit = !string.IsNullOrEmpty(_selectedUnit) && CanAfford(_selectedUnit);
            if (_selectedEntity < 0 && _simulation.Phase == BattlePhase.Preparing && (placingHero || placingUnit))
            {
                for (int i = 0; i < slots.Length; i++)
                {
                    if (!Occupied(units, slots[i].Id))
                        _openSlots.Add(slots[i]);
                }

                _world.SetSlotHighlights(_openSlots.ToArray(), true);
                if (_openSlots.Count > 0)
                {
                    double range = placingHero ? HeroRange() : 0d;
                    if (!placingHero)
                        UnitSpecRange(out range);
                    _world.ShowRange(_openSlots[0].X + 0.5d, _openSlots[0].Y + 0.5d, range);
                }
                else
                    _world.HideRange();
                return;
            }

            _world.SetSlotHighlights(null, false);
            for (int i = 0; i < units.Length; i++)
            {
                if (units[i].EntityId != _selectedEntity)
                    continue;
                _world.ShowRange(units[i].WorldX, units[i].WorldY, units[i].RangeTiles);
                return;
            }

            _world.HideRange();
        }

        void RefreshDetail(UnitView[] units)
        {
            UnitView selected = default;
            bool found = false;
            for (int i = 0; i < units.Length; i++)
            {
                if (units[i].EntityId == _selectedEntity)
                {
                    selected = units[i];
                    found = true;
                    break;
                }
            }

            if (_upgradeLabel != null)
                _upgradeLabel.text = string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.battle.upgrade"), found ? _simulation.UpgradeCostOf(selected.EntityId) : 0);
            if (_sellLabel != null)
            {
                int refund = found ? (int)System.Math.Floor(selected.Invested * 0.65d) : 0;
                _sellLabel.text = string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.battle.sell"), refund);
            }

            if (_priorityLabel != null)
                _priorityLabel.text = string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.battle.priority"), Loc.Get("ui.battle.priority." + (found ? selected.Priority.ToString().ToLowerInvariant() : "first")));
            WriteInfo();
        }

        void WriteInfo()
        {
            if (_info == null)
                return;
            ProfileState profile = ProfileService.Profile;
            RecruitedHero hero = TavernBook.FindHero(profile, _selectedHero);
            if (hero != null)
            {
                UnitSpec strike = TavernBook.BattleSpec(profile, hero);
                _info.text = HeroLabel(hero) + "\n"
                    + string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.tavern.hero"), RaceName(hero.RaceId), hero.Level, TavernBook.PhysicalOf(profile, hero), TavernBook.MagicOf(profile, hero), ClassName(hero), GearName(profile, hero))
                    + "\n" + strike.IntervalSeconds.ToString("0.##", CultureInfo.InvariantCulture) + " s · "
                    + strike.RangeTiles.ToString("0.#", CultureInfo.InvariantCulture)
                    + "\n" + Loc.Get("ui.battle.free");
                WriteLevels(profile, hero.Level, hero.ClassId, !string.IsNullOrEmpty(hero.SpecializationId), true, hero.Id, string.Empty);
                return;
            }

            string unitId = SelectedUnitId();
            if (!string.IsNullOrEmpty(unitId) || _selectedEntity >= 0)
            {
                int level = string.IsNullOrEmpty(unitId) ? 1 : TavernBook.LevelOf(profile, unitId);
                string name = !string.IsNullOrEmpty(unitId) ? NameOf(unitId) : string.Empty;
                string chosen = string.IsNullOrEmpty(unitId) ? string.Empty : ProgressClass(profile, unitId);
                _info.text = name + "\n"
                    + string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.company.level"), level) + "\n"
                    + chosen + "\n"
                    + Loc.Get("ui.battle.free");
                WriteLevels(profile, level, TavernBook.ClassIdOf(profile, unitId), !string.IsNullOrEmpty(TavernBook.SpecializationIdOf(profile, unitId)), false, string.Empty, unitId);
                return;
            }

            _info.text = Loc.Get("ui.battle.info_empty");
            if (_levelLabel != null)
                _levelLabel.text = Loc.Get("ui.battle.level_need");
            ShowStep(false, false);
        }

        void WriteLevels(ProfileState profile, int level, string classId, bool specialized, bool hero, string heroId, string unitId)
        {
            if (_levelLabel == null)
                return;
            if (level >= V1Math.LevelCap)
            {
                _levelLabel.text = Loc.Get("ui.battle.level_max");
                ShowStep(false, false);
                return;
            }

            bool classGate = level == V1Math.ClassLevel - 1;
            bool specGate = level == V1Math.SpecializationLevel - 1 && !string.IsNullOrEmpty(classId);
            if (classGate || specGate)
            {
                int cost = V1Math.TrainingCost(level);
                _levelLabel.text = string.Format(CultureInfo.InvariantCulture, Loc.Get(specGate ? "ui.tavern.train_spec" : "ui.tavern.train_class"), cost);
                ShowStep(false, false);
                return;
            }

            int one = hero ? TavernBook.QuoteTraining(profile, heroId, 1) : TavernBook.QuoteUnitTraining(profile, unitId, 1);
            _levelLabel.text = string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.battle.level"), level + 1, one > 0 ? one : V1Math.TrainingCost(level));
            int room = TavernBook.StepsBeforeChoice(level, classId, specialized);
            int five = room >= 5
                ? (hero ? TavernBook.QuoteTraining(profile, heroId, 5) : TavernBook.QuoteUnitTraining(profile, unitId, 5))
                : 0;
            int until = room > 1
                ? (hero ? TavernBook.QuoteTraining(profile, heroId, room) : TavernBook.QuoteUnitTraining(profile, unitId, room))
                : 0;
            if (_levelFiveLabel != null && five > 0)
                _levelFiveLabel.text = string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.battle.level_five"), five);
            if (_levelUntilLabel != null && until > 0)
                _levelUntilLabel.text = string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.battle.level_until"), level + room, until);
            ShowStep(five > 0, until > 0);
        }

        void ShowStep(bool five, bool until)
        {
            if (_levelFiveButton != null)
                _levelFiveButton.gameObject.SetActive(five);
            if (_levelUntilButton != null)
                _levelUntilButton.gameObject.SetActive(until);
        }

        bool CanAfford(string unitId)
        {
            if (!_costs.TryGetValue(unitId, out int cost))
                return false;
            return _simulation.Gold >= cost;
        }

        void UnitSpecRange(out double range)
        {
            if (_selectedUnit == null || !_ranges.TryGetValue(_selectedUnit, out range))
                range = 0d;
        }

        static bool Occupied(UnitView[] units, string slotId)
        {
            for (int i = 0; i < units.Length; i++)
            {
                if (units[i].SlotId == slotId)
                    return true;
            }

            return false;
        }

        int DeployedEntity(string token)
        {
            if (_simulation == null || string.IsNullOrEmpty(token))
                return -1;
            UnitView[] units = _simulation.CopyUnits();
            for (int i = 0; i < units.Length; i++)
            {
                if (units[i].Token == token)
                    return units[i].EntityId;
            }

            return -1;
        }

        void ReadPointers()
        {
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 position = mouse.position.ReadValue();
                if (mouse.leftButton.wasPressedThisFrame)
                    BeginPointer(position);
                else if (_dragEntity >= 0 && mouse.leftButton.isPressed && (position - _dragOrigin).sqrMagnitude > 144f)
                    HoldDrag(position);
                else if (_dragging && mouse.leftButton.isPressed)
                    _dragScreen = position;
                else if (mouse.leftButton.wasReleasedThisFrame)
                    EndPointer(position);
            }

            Touchscreen touch = Touchscreen.current;
            if (touch == null)
                return;
            for (int i = 0; i < touch.touches.Count; i++)
            {
                UnityEngine.InputSystem.Controls.TouchControl press = touch.touches[i];
                Vector2 position = press.position.ReadValue();
                if (press.press.wasPressedThisFrame)
                    BeginPointer(position);
                else if (_dragEntity >= 0 && press.press.isPressed && (position - _dragOrigin).sqrMagnitude > 144f)
                    HoldDrag(position);
                else if (_dragging && press.press.isPressed)
                    _dragScreen = position;
                else if (press.press.wasReleasedThisFrame)
                    EndPointer(position);
            }
        }

        void BeginPointer(Vector2 screen)
        {
            if (_simulation == null || cameraFit == null || IsOverUi(screen))
                return;
            int entity = HitUnit(screen);
            if (entity >= 0)
            {
                _dragEntity = entity;
                _dragOrigin = screen;
                _dragging = false;
                _selectedEntity = entity;
                _selectedUnit = null;
                _selectedHero = SelectedHeroId();
                Refresh();
                return;
            }

            _dragEntity = -1;
            PointerDown(screen, -1);
        }

        void EndPointer(Vector2 screen)
        {
            if (_dragEntity < 0)
                return;
            int entity = _dragEntity;
            bool dragged = _dragging;
            _dragEntity = -1;
            _dragging = false;
            if (_simulation != null)
                _simulation.SetHeld(entity, false);
            if (_world != null)
                _world.ClearDrag();
            if (!dragged || _simulation == null)
                return;
            string slot = HitSlot(screen);
            if (string.IsNullOrEmpty(slot))
            {
                SetStatus(Loc.Get("ui.battle.reason.unknown_slot"));
                return;
            }

            ShowCommand(_simulation.TryMove(entity, slot));
        }

        void HoldDrag(Vector2 screen)
        {
            if (!_dragging && _simulation != null)
                _simulation.SetHeld(_dragEntity, true);
            _dragging = true;
            _dragScreen = screen;
        }

        void FollowDrag()
        {
            if (_world == null)
                return;
            if (!_dragging || _dragEntity < 0 || cameraFit == null)
            {
                _world.ClearDrag();
                return;
            }

            Camera camera = cameraFit.GetComponent<Camera>();
            if (camera == null)
                return;
            Vector3 world = camera.ScreenToWorldPoint(new Vector3(_dragScreen.x, _dragScreen.y, 10f));
            _world.DragUnit(_dragEntity, world.x, world.y);
            Refresh();
        }

        int HitUnit(Vector2 screen)
        {
            Camera camera = cameraFit.GetComponent<Camera>();
            Vector3 world = camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 10f));
            UnitView[] units = _simulation.CopyUnits();
            for (int i = 0; i < units.Length; i++)
            {
                float dx = (float)units[i].WorldX - world.x;
                float dy = (float)units[i].WorldY - world.y;
                if (dx * dx + dy * dy <= 0.45f)
                    return units[i].EntityId;
            }

            return -1;
        }

        string HitSlot(Vector2 screen)
        {
            if (IsOverUi(screen))
                return null;
            Camera camera = cameraFit.GetComponent<Camera>();
            Vector3 world = camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 10f));
            SlotSpec[] slots = _simulation.Slots;
            string best = null;
            float bestDistance = 0.7f;
            for (int i = 0; i < slots.Length; i++)
            {
                float dx = (float)slots[i].X + 0.5f - world.x;
                float dy = (float)slots[i].Y + 0.5f - world.y;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = slots[i].Id;
                }
            }

            return best;
        }

        void AdvanceAuto()
        {
            ProfileState profile = ProfileService.Profile;
            bool hold = _dragging || _choosing || _simulation.Paused;
            if (_simulation.CopyUnits().Length == 0)
            {
                _autoArmed = false;
                _autoLeft = 0f;
                return;
            }

            if (profile != null && profile.AutoAdvance && _simulation.CanStartWave && !hold)
            {
                if (!_autoArmed)
                {
                    _autoArmed = true;
                    _autoLeft = profile.PrepSeconds < 1 ? 5f : profile.PrepSeconds;
                }

                _autoLeft -= Time.unscaledDeltaTime;
                if (_autoLeft <= 0f)
                {
                    _autoArmed = false;
                    _autoLeft = 0f;
                    ShowCommand(_simulation.TryStartWave());
                }

                return;
            }

            if (!hold)
            {
                _autoArmed = false;
                _autoLeft = 0f;
            }
        }

        string SelectedHeroId()
        {
            if (TryView(out UnitView view) && view.Token != null && view.Token.StartsWith("hero:", System.StringComparison.Ordinal))
                return view.Token.Substring(5);
            if (_selectedEntity >= 0)
                return string.Empty;
            return _selectedHero ?? string.Empty;
        }

        string SelectedUnitId()
        {
            if (TryView(out UnitView view))
            {
                if (view.Token != null && view.Token.StartsWith("hero:", System.StringComparison.Ordinal))
                    return string.Empty;
                if (!string.IsNullOrEmpty(view.Token))
                    return view.Token;
                return view.UnitId;
            }

            if (!string.IsNullOrEmpty(_selectedHero))
                return string.Empty;
            return _selectedUnit;
        }

        bool TryView(out UnitView view)
        {
            view = default;
            if (_simulation == null || _selectedEntity < 0)
                return false;
            UnitView[] units = _simulation.CopyUnits();
            for (int i = 0; i < units.Length; i++)
            {
                if (units[i].EntityId == _selectedEntity)
                {
                    view = units[i];
                    return true;
                }
            }

            return false;
        }

        void ApplyLevel(string heroId, string unitId)
        {
            ProfileState profile = ProfileService.Profile;
            if (profile == null || _simulation == null)
                return;
            if (!string.IsNullOrEmpty(heroId))
            {
                RecruitedHero hero = TavernBook.FindHero(profile, heroId);
                if (hero != null)
                    _simulation.SetLevel("hero:" + heroId, hero.Level);
            }

            if (!string.IsNullOrEmpty(unitId))
                _simulation.SetLevel(unitId, TavernBook.LevelOf(profile, unitId));
        }

        void SyncLevels()
        {
            ProfileState profile = ProfileService.Profile;
            if (profile == null || _simulation == null)
                return;
            for (int i = 0; i < _rosterIds.Count; i++)
                _simulation.SetLevel(_rosterIds[i], TavernBook.LevelOf(profile, _rosterIds[i]));
            if (profile.Heroes == null)
                return;
            for (int i = 0; i < profile.Heroes.Count; i++)
            {
                RecruitedHero hero = profile.Heroes[i];
                _simulation.SetLevel("hero:" + hero.Id, hero.Level);
                _simulation.RetuneHero("hero:" + hero.Id, TavernBook.BattleSpec(profile, hero));
            }
        }

        void RefreshTeamLabels()
        {
            ProfileState profile = ProfileService.Profile;
            if (profile == null)
                return;
            for (int i = 0; i < _rosterIds.Count; i++)
            {
                string id = _rosterIds[i];
                WriteSeat("Roster_" + id, NameOf(id) + "\n"
                    + string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.company.level"), TavernBook.LevelOf(profile, id)) + "\n"
                    + ProgressClass(profile, id));
            }

            if (profile.Heroes == null)
                return;
            for (int i = 0; i < profile.Heroes.Count; i++)
            {
                RecruitedHero hero = profile.Heroes[i];
                if (hero == null)
                    continue;
                WriteSeat("Team_" + hero.Id, TeamCaption(hero));
            }
        }

        static void WriteSeat(string name, string caption)
        {
            GameObject button = GameObject.Find(name);
            if (button == null)
                return;
            TMP_Text label = button.GetComponentInChildren<TMP_Text>();
            if (label != null)
                label.text = caption;
        }

        static string TeamCaption(RecruitedHero hero)
        {
            return HeroLabel(hero) + "\n"
                + string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.company.level"), hero.Level) + "\n"
                + ClassName(hero);
        }

        string ProgressClass(ProfileState profile, string unitId)
        {
            if (profile == null)
                return ClassOf(unitId);
            string spec = TavernBook.SpecializationIdOf(profile, unitId);
            string classId = TavernBook.ClassIdOf(profile, unitId);
            if (V1Content.IsLoaded && !string.IsNullOrEmpty(spec))
            {
                ClassCard card = V1Content.FindClass(spec);
                if (card != null && !string.IsNullOrEmpty(card.Name))
                    return card.Name;
            }

            if (V1Content.IsLoaded && !string.IsNullOrEmpty(classId))
            {
                ClassCard card = V1Content.FindClass(classId);
                if (card != null && !string.IsNullOrEmpty(card.Name))
                    return card.Name;
            }

            return ClassOf(unitId);
        }

        void OpenChoice(string heroId, string unitId, bool spec)
        {
            CloseChoice();
            _choosing = true;
            Canvas canvas = UiFactory.SceneCanvas();
            if (canvas == null)
                return;
            TMP_FontAsset font = UiFactory.FindFont();
            var root = new GameObject("BattleChoice", typeof(RectTransform));
            root.transform.SetParent(canvas.transform, false);
            UiFactory.Raise(root, 60);
            var rect = root.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var dim = root.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.02f, 0.02f, 0.78f);
            var panelObject = new GameObject("Panel", typeof(RectTransform));
            panelObject.transform.SetParent(root.transform, false);
            var panel = panelObject.GetComponent<RectTransform>();
            panel.anchorMin = new Vector2(0.18f, 0.08f);
            panel.anchorMax = new Vector2(0.82f, 0.92f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;
            var face = panelObject.AddComponent<Image>();
            face.color = new Color(0.08f, 0.07f, 0.05f, 0.98f);
            ArtSkin.Panel(face);
            Transform choiceColumn = UiFactory.Column(panel);
            UiFactory.Label("BattleChoiceTitle", choiceColumn, font, Loc.Get(spec ? "ui.tavern.spec_title" : "ui.tavern.class_title"));
            var picks = new List<string>();
            var names = new List<string>();
            ProfileState profile = ProfileService.Profile;
            if (spec)
            {
                string parent = !string.IsNullOrEmpty(heroId)
                    ? TavernBook.FindHero(profile, heroId)?.ClassId
                    : TavernBook.ClassIdOf(profile, unitId);
                var branches = new List<ClassCard>();
                if (V1Content.IsLoaded)
                    V1Content.CopyBranches(parent, branches);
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
                string choice = picks[i];
                string hero = heroId;
                string unit = unitId;
                string glance = ClassGlance.Line(choice);
                string caption = string.IsNullOrEmpty(glance) ? names[i] : names[i] + "\n" + glance;
                Button pick = UiFactory.Button("BattlePick_" + choice, choiceColumn, font, caption, () => ConfirmChoice(hero, unit, choice));
                LayoutElement pickLayout = pick.GetComponent<LayoutElement>();
                if (pickLayout != null)
                {
                    pickLayout.minHeight = 176f;
                    pickLayout.preferredHeight = 196f;
                }

                RecruitedHero shown = string.IsNullOrEmpty(heroId) ? null : TavernBook.FindHero(profile, heroId);
                string race = shown == null ? string.Empty : shown.RaceId;
                int previewLevel = spec ? V1Math.SpecializationLevel : V1Math.ClassLevel;
                string previewClass = spec
                    ? (shown == null ? TavernBook.ClassIdOf(profile, unitId) : shown.ClassId)
                    : choice;
                string previewSpec = spec ? choice : string.Empty;
                UiFactory.ShowPortrait(pick, ArtBindings.Preview(race, previewLevel, previewClass, previewSpec));
            }

            UiFactory.Button("BattleChoiceCancel", choiceColumn, font, Loc.Get("ui.common.cancel"), CloseChoice);
        }

        void ConfirmChoice(string heroId, string unitId, string choiceId)
        {
            ProfileState profile = ProfileService.Profile;
            bool trained = profile != null && !string.IsNullOrEmpty(heroId)
                ? TavernBook.TryTrain(profile, heroId, choiceId)
                : TavernBook.TryTrainUnit(profile, unitId, choiceId);
            CloseChoice();
            if (!trained)
            {
                SetStatus(Loc.Get("ui.tavern.poor"));
                return;
            }

            ProfileService.Save();
            ApplyLevel(heroId, unitId);
            Refresh();
        }

        void CloseChoice()
        {
            _choosing = false;
            GameObject existing = GameObject.Find("BattleChoice");
            if (existing == null)
                return;
            existing.SetActive(false);
            Destroy(existing);
        }

        static bool IsOverUi(Vector2 screen)
        {
            if (EventSystem.current == null)
                return false;
            var data = new PointerEventData(EventSystem.current);
            data.position = screen;
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            return hits.Count > 0;
        }

        void BuildHud(CatalogDocument document)
        {
            SafeAreaFitter safe = FindAnyObjectByType<SafeAreaFitter>();
            if (safe == null)
                return;
            TMP_FontAsset font = FindFont();
            Transform parent = safe.transform;
            float left = 360f;
            float right = 460f;
            float bottom = HudFrame.StatusBand;
            float top = HudFrame.TitleBand;
            Transform team = Dock("TeamDock", parent, true, left, bottom, top);
            Transform info = Dock("InfoDock", parent, false, right, bottom, top);
            var stack = info.gameObject.AddComponent<VerticalLayoutGroup>();
            stack.padding = new RectOffset(12, 12, 12, 12);
            stack.spacing = 8f;
            stack.childAlignment = TextAnchor.UpperCenter;
            stack.childControlWidth = true;
            stack.childControlHeight = true;
            stack.childForceExpandWidth = true;
            stack.childForceExpandHeight = false;
            FillTeam(team, font);
            Transform metrics = Row("MetricsActions", info, 80f);
            _gold = Label("GoldLabel", metrics, font, 24, 80f);
            _gate = Label("GateLabel", metrics, font, 24, 80f);
            _wave = Label("WaveLabel", metrics, font, 24, 80f);
            _info = DockLabel("InfoBody", info, font);
            _info.alignment = TextAlignmentOptions.TopLeft;
            LayoutElement infoLayout = _info.gameObject.AddComponent<LayoutElement>();
            infoLayout.minHeight = 160f;
            infoLayout.flexibleHeight = 1f;
            Transform levels = Row("LevelRow", info, 84f);
            LayoutElement levelRow = levels.GetComponent<LayoutElement>();
            if (levelRow != null)
            {
                levelRow.flexibleHeight = 0f;
                levelRow.minHeight = 76f;
                levelRow.preferredHeight = 84f;
            }

            _levelLabel = ButtonLabel("LevelButton", levels, font, LevelSelected, out _levelButton);
            _levelFiveLabel = ButtonLabel("LevelFive", levels, font, LevelFive, out _levelFiveButton);
            _levelUntilLabel = ButtonLabel("LevelUntil", levels, font, LevelUntil, out _levelUntilButton);
            StretchLevel(_levelButton);
            StretchLevel(_levelFiveButton);
            StretchLevel(_levelUntilButton);
            Transform controls = Row("BattleControls", info, UiMetrics.ButtonHeight);
            _pauseLabel = ButtonLabel("PauseButton", controls, font, TogglePause, out _);
            _speedLabel = ButtonLabel("SpeedButton", controls, font, ToggleSpeed, out _);
            Transform waveRow = Row("WaveControls", info, UiMetrics.ButtonHeight);
            _startLabel = ButtonLabel("StartWaveButton", waveRow, font, StartWave, out _startButton);
            _startLabel.text = Loc.Get("ui.battle.start_wave");
            _autoLabel = ButtonLabel("AutoWaveButton", waveRow, font, ToggleAuto, out _);
            _autoLabel.text = Loc.Get("ui.battle.auto");
            _repeatLabel = ButtonLabel("AutoRepeatButton", info, font, ToggleRepeat, out _);
            _repeatLabel.text = Loc.Get("ui.battle.repeat");
            Transform fieldRow = Row("FieldControls", info, UiMetrics.ButtonHeight);
            _recallLabel = ButtonLabel("RecallButton", fieldRow, font, SellSelected, out _recallButton);
            _recallLabel.text = Loc.Get("ui.battle.recall");
            TMP_Text companyLabel = ButtonLabel("CompanyButton", fieldRow, font, ShowCompanyModal, out _companyButton);
            companyLabel.text = Loc.Get("ui.battle.company");
            LiftStatus();
            EnsureWaveStrip();

            var window = new GameObject("MapWindow", typeof(RectTransform));
            window.transform.SetParent(parent, false);
            _mapWindow = window.GetComponent<RectTransform>();
            _mapWindow.anchorMin = Vector2.zero;
            _mapWindow.anchorMax = Vector2.one;
            _mapWindow.offsetMin = new Vector2(left, bottom);
            _mapWindow.offsetMax = new Vector2(-right, -top);
        }

        static Transform Dock(string name, Transform parent, bool left, float width, float bottom, float top)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(left ? 0f : 1f, 0f);
            rect.anchorMax = new Vector2(left ? 0f : 1f, 1f);
            rect.pivot = new Vector2(left ? 0f : 1f, 0.5f);
            rect.sizeDelta = new Vector2(width, 0f);
            rect.offsetMin = new Vector2(left ? 0f : -width, bottom);
            rect.offsetMax = new Vector2(left ? width : 0f, -top);
            var image = go.AddComponent<Image>();
            image.color = new Color(0.08f, 0.07f, 0.06f, 0.94f);
            ArtSkin.Panel(image);
            return go.transform;
        }

        void FillTeam(Transform dock, TMP_FontAsset font)
        {
            ProfileState profile = ProfileService.Profile;
            List<RecruitedHero> prepared = CompanyRoster.Members(profile);
            bool heroes = prepared.Count > 0;
            int shown = 0;
            if (heroes)
            {
                int count = prepared.Count > 6 ? 6 : prepared.Count;
                for (int i = 0; i < count; i++)
                {
                    RecruitedHero hero = prepared[i];
                    string heroId = hero.Id;
                    string caption = TeamCaption(hero);
                    TMP_Text label = ButtonLabel("Team_" + hero.Id, dock, font, () => SelectHero(heroId), out Button button);
                    label.text = caption;
                    Seat(button, shown);
                    shown++;
                }
            }
            else
            {
                for (int i = 0; i < _rosterIds.Count && shown < 6; i++)
                {
                    string id = _rosterIds[i];
                    TMP_Text label = ButtonLabel("Roster_" + id, dock, font, () => SelectRoster(id), out Button button);
                    int level = profile == null ? 1 : TavernBook.LevelOf(profile, id);
                    label.text = NameOf(id) + "\n"
                        + string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.company.level"), level) + "\n"
                        + ProgressClass(profile, id);
                    Seat(button, shown);
                    shown++;
                }
            }

            while (shown < 6)
            {
                TMP_Text label = ButtonLabel("TeamEmpty_" + shown.ToString(CultureInfo.InvariantCulture), dock, font, () => { }, out Button button);
                label.text = Loc.Get("ui.battle.empty_slot");
                button.interactable = false;
                Seat(button, shown);
                shown++;
            }
        }

        static void Seat(Button button, int index)
        {
            var rect = button.GetComponent<RectTransform>();
            float height = 1f / 6f;
            rect.anchorMin = new Vector2(0f, 1f - (index + 1) * height);
            rect.anchorMax = new Vector2(1f, 1f - index * height);
            rect.offsetMin = new Vector2(8f, 8f);
            rect.offsetMax = new Vector2(-8f, -8f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            LayoutElement layout = button.GetComponent<LayoutElement>();
            if (layout != null)
            {
                layout.minHeight = 112f;
                layout.preferredHeight = 112f;
                layout.minWidth = 148f;
            }
        }

        static TMP_Text DockLabel(string name, Transform parent, TMP_FontAsset font)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0.28f);
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(16f, 8f);
            rect.offsetMax = new Vector2(-16f, -12f);
            var text = go.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = 24f;
            text.enableAutoSizing = true;
            text.fontSizeMin = 16f;
            text.fontSizeMax = 28f;
            text.color = new Color(0.91f, 0.84f, 0.68f, 1f);
            text.alignment = TextAlignmentOptions.TopLeft;
            text.enableWordWrapping = true;
            text.raycastTarget = false;
            return text;
        }

        void MarkHit(BattleEvent battleEvent)
        {
            string family = null;
            if (battleEvent.Token == "execute")
                family = "critical";
            else if (battleEvent.Token == "splash")
                family = "impact";
            else if (battleEvent.Token == "dot")
                family = "poison";
            else if (battleEvent.Token == "magic")
                family = "burn";
            else if (battleEvent.Token == "onkill")
                family = "shadow";
            if (family != null)
                _world.PlayMark((float)battleEvent.X, (float)battleEvent.Y, family);
        }

        string StyleOf(BattleEvent battleEvent)
        {
            string token = battleEvent == null ? string.Empty : battleEvent.Token;
            if (!string.IsNullOrEmpty(token) && token.StartsWith("hero:", System.StringComparison.Ordinal))
            {
                ProfileState profile = ProfileService.Profile;
                RecruitedHero hero = TavernBook.FindHero(profile, token.Substring(5));
                if (hero != null)
                {
                    string kit = string.IsNullOrEmpty(hero.SpecializationId) ? hero.ClassId : hero.SpecializationId;
                    return AttackStyle.Resolve(hero.RaceId, kit, WeaponSubtype(profile, hero));
                }
            }

            if (token == "archer")
                return AttackStyle.Projectile;
            if (token == "runemage")
                return AttackStyle.Burn;
            return AttackStyle.Slash;
        }

        static string WeaponSubtype(ProfileState profile, RecruitedHero hero)
        {
            if (profile == null || hero == null || !V1Content.IsLoaded)
                return string.Empty;
            OwnedItem item = TavernBook.FindItem(profile, hero.WeaponId);
            if (item == null)
                return string.Empty;
            ItemCard card = V1Content.FindItem(item.OfferId);
            return card == null ? string.Empty : card.Subtype;
        }

        string ClassOf(string unitId)
        {
            if (_catalog == null)
                return string.Empty;
            for (int i = 0; i < _catalog.Units.Count; i++)
            {
                if (_catalog.Units[i].Id == unitId)
                    return _catalog.Units[i].ClassName ?? string.Empty;
            }

            return string.Empty;
        }

        double HeroRange()
        {
            ProfileState profile = ProfileService.Profile;
            RecruitedHero hero = TavernBook.FindHero(profile, _selectedHero);
            if (hero == null)
                return 0d;
            return TavernBook.BattleSpec(profile, hero).RangeTiles;
        }

        static string HeroLabel(RecruitedHero hero)
        {
            if (hero == null)
                return string.Empty;
            if (!string.IsNullOrEmpty(hero.Name))
                return hero.Name;
            return RaceName(hero.RaceId);
        }

        static string RaceName(string raceId)
        {
            string key = "ui.race." + raceId;
            string text = Loc.Get(key);
            return text == key ? raceId : text;
        }

        static string ClassName(RecruitedHero hero)
        {
            if (hero == null || string.IsNullOrEmpty(hero.ClassId))
                return Loc.Get("ui.tavern.noclass");
            string key = "ui.class." + hero.ClassId;
            string text = Loc.Get(key);
            return text == key ? hero.ClassId : text;
        }

        static string GearName(ProfileState profile, RecruitedHero hero)
        {
            if (profile == null || hero == null)
                return Loc.Get("ui.battle.no_gear");
            string weapon = OfferName(profile, hero.WeaponId);
            string armor = OfferName(profile, hero.ArmorId);
            string accessory = OfferName(profile, hero.AccessoryId);
            if (weapon == null && armor == null && accessory == null)
                return Loc.Get("ui.battle.no_gear");
            return (weapon ?? "—") + " / " + (armor ?? "—") + " / " + (accessory ?? "—");
        }

        static string OfferName(ProfileState profile, string itemId)
        {
            OwnedItem item = TavernBook.FindItem(profile, itemId);
            if (item == null)
                return null;
            ItemCard card = V1Content.FindItem(item.OfferId);
            return card != null && !string.IsNullOrEmpty(card.Name) ? card.Name : item.OfferId;
        }

        void ReadKeys()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || _settled)
                return;
            if (GameObject.Find("ResultOverlay") != null)
                return;
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                if (GameObject.Find("AbandonOverlay") != null)
                    DestroyOverlay("AbandonOverlay");
                else
                    BackToMenu();
                return;
            }

            if (GameObject.Find("AbandonOverlay") != null)
                return;
            if (keyboard.spaceKey.wasPressedThisFrame)
                Shortcut("pause");
            else if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame)
                Shortcut("speed1");
            else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame)
                Shortcut("speed2");
            else if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame)
                Shortcut("speed3");
            else if (keyboard.digit4Key.wasPressedThisFrame || keyboard.numpad4Key.wasPressedThisFrame)
                Shortcut("speed4");
            else if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
                Shortcut("wave");
        }

        public void Shortcut(string name)
        {
            if (_simulation == null || _settled || GameObject.Find("ResultOverlay") != null)
                return;
            if (name == "back")
            {
                if (GameObject.Find("AbandonOverlay") != null)
                    DestroyOverlay("AbandonOverlay");
                else
                    BackToMenu();
                return;
            }

            if (GameObject.Find("AbandonOverlay") != null)
                return;
            if (name == "pause")
                TogglePause();
            else if (name == "speed1")
                ShowCommand(_simulation.TrySetSpeed(1));
            else if (name == "speed2")
                ShowCommand(_simulation.TrySetSpeed(2));
            else if (name == "speed3")
                ShowCommand(_simulation.TrySetSpeed(3));
            else if (name == "speed4")
                ShowCommand(_simulation.TrySetSpeed(4));
            else if (name == "wave")
                StartWave();
        }

        static string NamedDebut(string debut)
        {
            if (string.IsNullOrEmpty(debut) || !CampaignPlan.IsLoaded)
                return string.Empty;
            string[] ids = debut.Split(',');
            var names = new List<string>();
            IList<EnemyDefinition> foes = CampaignPlan.Enemies();
            for (int i = 0; i < ids.Length; i++)
            {
                string name = ids[i];
                for (int enemy = 0; enemy < foes.Count; enemy++)
                {
                    if (foes[enemy].Id == ids[i])
                    {
                        name = foes[enemy].Name;
                        break;
                    }
                }

                if (!string.IsNullOrEmpty(name))
                    names.Add(name);
            }

            return string.Join(", ", names);
        }

        string WavePreview()
        {
            SpawnGroupSpec[] groups = _simulation.CopyNextWave();
            if (groups == null || groups.Length == 0 || !_simulation.CanStartWave)
                return Loc.Get("ui.battle.start_wave");
            var ids = new List<string>();
            var counts = new List<int>();
            for (int i = 0; i < groups.Length; i++)
            {
                SpawnGroupSpec group = groups[i];
                if (group == null || group.Count <= 0 || string.IsNullOrEmpty(group.EnemyId))
                    continue;
                int found = ids.IndexOf(group.EnemyId);
                if (found < 0)
                {
                    ids.Add(group.EnemyId);
                    counts.Add(group.Count);
                }
                else
                    counts[found] += group.Count;
            }

            var parts = new List<string>();
            IList<EnemyDefinition> named = CampaignPlan.IsLoaded ? CampaignPlan.Enemies() : null;
            for (int i = 0; i < ids.Count; i++)
            {
                string name = ids[i];
                EnemyDefinition sheet = null;
                if (named != null)
                {
                    for (int enemy = 0; enemy < named.Count; enemy++)
                    {
                        if (named[enemy].Id == ids[i])
                        {
                            sheet = named[enemy];
                            name = sheet.Name;
                            break;
                        }
                    }
                }

                if (sheet != null && (sheet.PhysicalResist > 0d || sheet.MagicResist > 0d))
                {
                    int physical = (int)Math.Round(sheet.PhysicalResist * 100d, MidpointRounding.AwayFromZero);
                    int magic = (int)Math.Round(sheet.MagicResist * 100d, MidpointRounding.AwayFromZero);
                    name = name + " " + physical.ToString(CultureInfo.InvariantCulture) + "/" + magic.ToString(CultureInfo.InvariantCulture);
                }

                parts.Add(string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.battle.preview"), name, counts[i]));
            }

            string debut = NamedDebut(CampaignPlan.Debut(routeId, _simulation.NextWaveNumber));
            if (!string.IsNullOrEmpty(debut))
                parts.Add(string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.battle.debut"), debut));

            if (parts.Count == 0)
                return Loc.Get("ui.battle.start_wave");
            return Loc.Get("ui.battle.start_wave") + "\n" + string.Join("  ", parts);
        }

        void FrameMap()
        {
            _framedWidth = Screen.width;
            _framedHeight = Screen.height;
            _framedSafe = Screen.safeArea;
            if (_mapWindow == null || cameraFit == null)
                return;
            Canvas.ForceUpdateCanvases();
            var corners = new Vector3[4];
            _mapWindow.GetWorldCorners(corners);
            Canvas canvas = _mapWindow.GetComponentInParent<Canvas>();
            Camera uiCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            Vector2 bottomLeft = RectTransformUtility.WorldToScreenPoint(uiCamera, corners[0]);
            Vector2 topRight = RectTransformUtility.WorldToScreenPoint(uiCamera, corners[2]);
            float width = Mathf.Max(1f, Screen.width);
            float height = Mathf.Max(1f, Screen.height);
            var view = Rect.MinMaxRect(bottomLeft.x / width, bottomLeft.y / height, topRight.x / width, topRight.y / height);
            view.x = Mathf.Clamp01(view.x);
            view.y = Mathf.Clamp01(view.y);
            view.width = Mathf.Clamp(view.width, 0.2f, 1f - view.x);
            view.height = Mathf.Clamp(view.height, 0.2f, 1f - view.y);
            cameraFit.SetViewport(view);
        }

        void CreateRosterButton(Transform parent, TMP_FontAsset font, CatalogDocument document, string id)
        {
            UnitDefinition unit = null;
            for (int i = 0; i < document.Units.Count; i++)
            {
                if (document.Units[i].Id == id)
                    unit = document.Units[i];
            }

            string caption = unit == null ? id : unit.Name + "\n" + Whole(unit == null ? 0d : unit.DeployCost);
            TMP_Text label = ButtonLabel("Roster_" + id, parent, font, () => SelectRoster(id), out _);
            label.text = caption;
            LayoutElement layout = label.transform.parent.GetComponent<LayoutElement>();
            if (layout != null)
            {
                layout.minWidth = 240f;
                layout.preferredWidth = 280f;
            }
        }

        static Transform HorizontalScroll(string name, Transform parent)
        {
            var host = new GameObject(name, typeof(RectTransform));
            host.transform.SetParent(parent, false);
            var hostRect = host.GetComponent<RectTransform>();
            hostRect.anchorMin = Vector2.zero;
            hostRect.anchorMax = Vector2.one;
            var hostLayout = host.AddComponent<LayoutElement>();
            hostLayout.flexibleWidth = 1f;
            hostLayout.minWidth = 280f;
            hostLayout.minHeight = UiMetrics.ButtonHeight;
            var scroll = host.AddComponent<ScrollRect>();
            scroll.horizontal = true;
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var viewport = new GameObject("Viewport", typeof(RectTransform));
            viewport.transform.SetParent(host.transform, false);
            var viewRect = viewport.GetComponent<RectTransform>();
            viewRect.anchorMin = Vector2.zero;
            viewRect.anchorMax = Vector2.one;
            viewRect.offsetMin = Vector2.zero;
            viewRect.offsetMax = Vector2.zero;
            viewport.AddComponent<RectMask2D>();
            viewport.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f);
            var content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(viewport.transform, false);
            var contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 0f);
            contentRect.anchorMax = new Vector2(0f, 1f);
            contentRect.pivot = new Vector2(0f, 0.5f);
            contentRect.sizeDelta = new Vector2(0f, 0f);
            var layout = content.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.padding = new RectOffset(4, 4, 0, 0);
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            var fitter = content.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewRect;
            scroll.content = contentRect;
            return content.transform;
        }

        static Transform Edge(string name, Transform parent, bool underTop, float lift, float height)
        {
            Transform bar = Bar(name, parent, underTop, lift, height);
            var image = bar.gameObject.AddComponent<Image>();
            image.color = new Color(0.08f, 0.07f, 0.06f, 0.94f);
            image.raycastTarget = true;
            ArtSkin.Panel(image);
            return bar;
        }

        static Transform Bar(string name, Transform parent, bool underTop, float lift, float height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            if (underTop)
            {
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(1f, 1f);
                rect.pivot = new Vector2(0.5f, 1f);
                rect.sizeDelta = new Vector2(0f, height);
                rect.anchoredPosition = new Vector2(0f, -lift);
            }
            else
            {
                rect.anchorMin = new Vector2(0f, 0f);
                rect.anchorMax = new Vector2(1f, 0f);
                rect.pivot = new Vector2(0.5f, 0f);
                rect.sizeDelta = new Vector2(0f, height);
                rect.anchoredPosition = new Vector2(0f, lift);
            }

            var layout = go.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 4, 4);
            layout.spacing = 4f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            return go.transform;
        }

        static Transform Row(string name, Transform parent, float minHeight = 112f)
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
            element.minHeight = minHeight;
            element.preferredHeight = minHeight;
            element.flexibleHeight = 1f;
            return go.transform;
        }

        static TMP_Text Label(string name, Transform parent, TMP_FontAsset font, int size, float minHeight)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = size;
            text.enableAutoSizing = true;
            text.fontSizeMin = 16;
            text.fontSizeMax = size;
            text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.color = new Color(0.91f, 0.84f, 0.68f, 1f);
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            var layout = go.AddComponent<LayoutElement>();
            layout.minHeight = minHeight;
            layout.preferredHeight = minHeight;
            layout.minWidth = 120f;
            layout.flexibleWidth = 1f;
            return text;
        }

        static void StretchLevel(Button button)
        {
            if (button == null)
                return;
            LayoutElement layout = button.GetComponent<LayoutElement>();
            if (layout == null)
                return;
            layout.minWidth = 0f;
            layout.minHeight = 72f;
            layout.preferredHeight = 76f;
            layout.flexibleWidth = 1f;
            layout.flexibleHeight = 0f;
        }

        static TMP_Text ButtonLabel(string name, Transform parent, TMP_FontAsset font, UnityEngine.Events.UnityAction action, out Button button)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = new Color(0.18f, 0.15f, 0.12f, 1f);
            button = go.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = image.color;
            colors.highlightedColor = new Color(0.28f, 0.22f, 0.16f, 1f);
            colors.pressedColor = new Color(0.42f, 0.32f, 0.18f, 1f);
            colors.selectedColor = colors.highlightedColor;
            button.colors = colors;
            ArtSkin.ButtonFace(image, button);
            button.onClick.AddListener(ArtAudio.Click);
            button.onClick.AddListener(action);
            var layout = go.AddComponent<LayoutElement>();
            layout.minHeight = UiMetrics.ButtonHeight;
            layout.preferredHeight = UiMetrics.ButtonHeight;
            layout.minWidth = 148f;
            layout.flexibleWidth = 0f;
            var labelObject = new GameObject("Label", typeof(RectTransform));
            labelObject.transform.SetParent(go.transform, false);
            var rect = labelObject.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(8f, 4f);
            rect.offsetMax = new Vector2(-8f, -4f);
            var text = labelObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = 24;
            text.enableAutoSizing = true;
            text.fontSizeMin = 14;
            text.fontSizeMax = 24;
            text.enableWordWrapping = true;
            text.overflowMode = TextOverflowModes.Truncate;
            text.color = new Color(0.91f, 0.84f, 0.68f, 1f);
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }

        static TMP_FontAsset FindFont()
        {
            return UiFactory.FindFont();
        }

        static string Whole(double value)
        {
            return System.Math.Round(value, MidpointRounding.AwayFromZero).ToString(CultureInfo.InvariantCulture);
        }

        string NameOf(string id)
        {
            if (id != null && _names.TryGetValue(id, out string name))
                return name;
            return id ?? string.Empty;
        }

        static string Reason(string reason)
        {
            string key = "ui.battle.reason." + reason;
            string text = Loc.Get(key);
            return text == key ? reason : text;
        }

        void SetStatus(string value)
        {
            if (status != null)
                status.text = value;
        }

        void Apply(string value)
        {
            if (string.IsNullOrEmpty(value) && _simulation != null && _simulation.Phase == BattlePhase.Preparing)
                value = Loc.Get("ui.battle.preparing");
            SetStatus(value);
            Refresh();
        }

        void ShowFailure(string detail)
        {
            if (title != null)
                title.text = Loc.Get("ui.battle.title");
            SetStatus(Loc.Get("ui.battle.catalog_error"));
            Debug.LogError(detail);
        }

        static RouteDefinition FindRoute(CatalogDocument document, string id)
        {
            for (int i = 0; i < document.Routes.Count; i++)
            {
                if (document.Routes[i].Id == id)
                    return document.Routes[i];
            }

            return null;
        }
    }
}
