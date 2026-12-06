using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using Umbral.Application.BattleSession;
using Umbral.Application.Catalog;
using Umbral.Application.Progression;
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
    public sealed class BattleShellController : MonoBehaviour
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
        TMP_Text _gold;
        TMP_Text _gate;
        TMP_Text _wave;
        TMP_Text _pauseLabel;
        TMP_Text _speedLabel;
        TMP_Text _upgradeLabel;
        TMP_Text _sellLabel;
        TMP_Text _priorityLabel;
        Button _startButton;
        AudioSource _audio;
        string _selectedUnit;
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
            if (backLabel != null)
                backLabel.text = Loc.Get("ui.battle.back");
            if (assets == null)
                assets = Resources.Load<UmbralAssetCatalog>("Umbral/UmbralAssetCatalog");
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;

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
            if (route == null || !CampaignBook.RouteUnlocked(route.RouteIndex, profile.CompletedRoutes))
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

            var ranks = new Dictionary<string, int>();
            for (int i = 0; i < _rosterIds.Count; i++)
                ranks[_rosterIds[i]] = CampaignBook.RankOf(profile, _rosterIds[i]);
            if (string.IsNullOrEmpty(GameLaunch.RunId))
                GameLaunch.Prepare(profile, route.Id);

            _simulation = BattleCatalog.Create(
                document,
                route.Id,
                route.Waves,
                _rosterIds,
                ranks,
                GameLaunch.Seed,
                GameLaunch.RunId,
                profile.CompletedRoutes);
            ProfileService.BeginRun(GameLaunch.RunId, GameLaunch.Seed);
            _clock = new BattleClock();
            if (title != null)
                title.text = route.Name;
            if (cameraFit != null)
                cameraFit.SetMap(route.Width, route.Height);
            if (map != null)
                map.Build(route, assets);

            var worldObject = new GameObject("BattleWorld");
            _world = worldObject.AddComponent<BattleWorldView>();
            _world.Bind(assets);
            BuildHud(document);
            FrameMap();
            Apply(null);
        }

        void Update()
        {
            if (_simulation == null)
                return;
            if (Screen.width != _framedWidth || Screen.height != _framedHeight)
                FrameMap();
            ReadPointers();
            _clock.Advance(_simulation, Time.unscaledDeltaTime, 8);
            BattleEvent[] events = _simulation.ConsumeEvents();
            for (int i = 0; i < events.Length; i++)
                PresentEvent(events[i]);
            Refresh();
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
            _selectedEntity = -1;
            if (status != null)
                status.text = string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.battle.selected"), NameOf(unitId));
            Refresh();
        }

        public void ActivateSlot(string slotId)
        {
            if (_simulation == null || string.IsNullOrEmpty(_selectedUnit))
                return;
            ShowCommand(_simulation.TryPlace(_selectedUnit, slotId));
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
                float dx = slots[i].X + 0.5f - world.x;
                float dy = slots[i].Y + 0.5f - world.y;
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

        public void ToggleSpeed()
        {
            if (_simulation == null)
                return;
            int next = _simulation.Speed == 1 ? 2 : 1;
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

            TargetPriority next = current == TargetPriority.Nearest ? TargetPriority.First : current + 1;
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
                SetStatus(string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.battle.placed"), _simulation.Gold));
            Refresh();
        }

        void PresentEvent(BattleEvent battleEvent)
        {
            if (battleEvent.Kind == BattleEventKind.Attacked && _world != null)
                _world.PlayAttack(battleEvent);
            if (_audio == null || assets == null)
                return;
            string cue = null;
            if (battleEvent.Kind == BattleEventKind.UnitPlaced)
                cue = "place";
            else if (battleEvent.Kind == BattleEventKind.Attacked)
                cue = "hit";
            else if (battleEvent.Kind == BattleEventKind.Killed)
                cue = "kill";
            else if (battleEvent.Kind == BattleEventKind.WaveStarted)
                cue = "wave";
            else if (battleEvent.Kind == BattleEventKind.RunEnded)
                cue = battleEvent.Token == BattlePhase.Victory.ToString() ? "victory" : "defeat";
            if (cue == null)
                return;
            AudioClip clip = assets.FindAudio(cue);
            if (clip != null)
                _audio.PlayOneShot(clip);
        }

        void Refresh()
        {
            if (_simulation == null)
                return;
            if (_gold != null)
                _gold.text = string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.battle.gold"), _simulation.Gold);
            if (_gate != null)
                _gate.text = string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.battle.gate"), Whole(_simulation.GateHp));
            if (_wave != null)
            {
                string number = _simulation.CurrentWaveNumber == 0 ? "—" : _simulation.CurrentWaveNumber.ToString(CultureInfo.InvariantCulture);
                _wave.text = string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.battle.wave"), number, _simulation.WaveCount);
            }

            if (_pauseLabel != null)
                _pauseLabel.text = Loc.Get(_simulation.Paused ? "ui.battle.resume" : "ui.battle.pause");
            if (_speedLabel != null)
                _speedLabel.text = string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.battle.speed"), _simulation.Speed);
            if (_startButton != null)
                _startButton.interactable = _simulation.CanStartWave;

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
            if (_simulation.Phase == BattlePhase.Victory || _simulation.Phase == BattlePhase.Defeat)
                return;
            if (!_simulation.Paused)
                _simulation.TryTogglePause();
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
            Canvas canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null)
                return;
            Transform column = OverlayColumn("AbandonOverlay");
            TMP_FontAsset font = UiFactory.FindFont();
            UiFactory.Label("AbandonBody", column, font, Loc.Get("ui.battle.abandon_body"));
            UiFactory.Button("AbandonConfirm", column, font, Loc.Get("ui.common.confirm"), ConfirmAbandon);
            UiFactory.Button("AbandonCancel", column, font, Loc.Get("ui.common.cancel"), () => DestroyOverlay("AbandonOverlay"));
        }

        void ShowResult(RunOutcome outcome, SettlementReport report)
        {
            DestroyOverlay("AbandonOverlay");
            Transform column = OverlayColumn("ResultOverlay");
            TMP_FontAsset font = UiFactory.FindFont();
            string title = outcome.Finish == RunFinish.Victory
                ? Loc.Get("ui.result.victory")
                : outcome.Finish == RunFinish.Defeat ? Loc.Get("ui.result.defeat") : Loc.Get("ui.result.abandon");
            UiFactory.Label("ResultTitle", column, font, title);
            UiFactory.Label("ResultSummary", column, font, string.Format(
                CultureInfo.InvariantCulture,
                Loc.Get("ui.result.summary"),
                outcome.WaveReached,
                outcome.Kills,
                outcome.Leaks,
                Whole(outcome.GateHp)));
            if (report != null && report.Duplicate)
                UiFactory.Label("ResultDuplicate", column, font, Loc.Get("ui.result.duplicate"));
            int xp = report == null ? 0 : report.XpEach;
            UiFactory.Label("ResultXp", column, font, string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.result.xp"), xp));
            int medal = report == null ? 0 : report.Medal;
            UiFactory.Label("ResultMedal", column, font, string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.result.medal"), medal));
            string ranks = report == null || report.RankChanges.Count == 0 ? "—" : string.Join(", ", report.RankChanges);
            UiFactory.Label("ResultRanks", column, font, string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.result.rank"), ranks));
            string unlocks = "—";
            if (report != null && (report.UnlockedUnits.Count > 0 || report.UnlockedRoutes.Count > 0))
                unlocks = string.Join(", ", report.UnlockedUnits) + " " + string.Join(", ", report.UnlockedRoutes);
            UiFactory.Label("ResultUnlocks", column, font, string.Format(CultureInfo.InvariantCulture, Loc.Get("ui.result.unlock"), unlocks));
            UiFactory.Button("ResultRepeat", column, font, Loc.Get("ui.result.repeat"), () =>
            {
                GameLaunch.Prepare(ProfileService.Profile, routeId);
                SceneManager.LoadScene(gameObject.scene.name);
            });
            UiFactory.Button("ResultContinue", column, font, Loc.Get("ui.result.continue"), () => SceneManager.LoadScene(menuScene));
        }

        Transform OverlayColumn(string name)
        {
            DestroyOverlay(name);
            Canvas canvas = FindAnyObjectByType<Canvas>();
            RectTransform panel = UiFactory.Full(name, canvas != null ? canvas.transform : transform);
            return UiFactory.Column(panel);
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
            if (!string.IsNullOrEmpty(_selectedUnit) && _simulation.Phase == BattlePhase.Preparing && CanAfford(_selectedUnit))
            {
                for (int i = 0; i < slots.Length; i++)
                {
                    if (!Occupied(units, slots[i].Id))
                        _openSlots.Add(slots[i]);
                }

                _world.SetSlotHighlights(_openSlots.ToArray(), true);
                if (_openSlots.Count > 0)
                {
                    UnitSpecRange(out double range);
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

        void ReadPointers()
        {
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                PointerDown(mouse.position.ReadValue(), -1);
            Touchscreen touch = Touchscreen.current;
            if (touch == null)
                return;
            for (int i = 0; i < touch.touches.Count; i++)
            {
                UnityEngine.InputSystem.Controls.TouchControl press = touch.touches[i];
                if (press.press.wasPressedThisFrame)
                    PointerDown(press.position.ReadValue(), press.touchId.ReadValue());
            }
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

            var metrics = Edge("MetricsBar", parent, true, 128f, 64f);
            Transform metricsTop = Row("MetricsReadout", metrics, 48f);
            _gold = Label("GoldLabel", metricsTop, font, 28, 48f);
            _gate = Label("GateLabel", metricsTop, font, 28, 48f);
            _wave = Label("WaveLabel", metricsTop, font, 28, 48f);

            Transform commands = Column("CommandBar", parent, false);
            _pauseLabel = ButtonLabel("PauseButton", commands, font, TogglePause, out _);
            _speedLabel = ButtonLabel("SpeedButton", commands, font, ToggleSpeed, out _);
            ButtonLabel("StartWaveButton", commands, font, StartWave, out _startButton).text = Loc.Get("ui.battle.start_wave");
            _upgradeLabel = ButtonLabel("UpgradeButton", commands, font, UpgradeSelected, out _);
            _sellLabel = ButtonLabel("SellButton", commands, font, SellSelected, out _);
            _priorityLabel = ButtonLabel("PriorityButton", commands, font, CyclePriority, out _);

            Transform roster = Column("RosterBar", parent, true);
            for (int i = 0; i < _rosterIds.Count; i++)
                CreateRosterButton(roster, font, document, _rosterIds[i]);

            var window = new GameObject("MapWindow", typeof(RectTransform));
            window.transform.SetParent(parent, false);
            _mapWindow = window.GetComponent<RectTransform>();
            _mapWindow.anchorMin = Vector2.zero;
            _mapWindow.anchorMax = Vector2.one;
            _mapWindow.offsetMin = new Vector2(ColumnWidth, BottomReserve);
            _mapWindow.offsetMax = new Vector2(-ColumnWidth, -(TopReserve + ReadoutHeight));
        }

        const float ColumnWidth = 320f;
        const float TopReserve = 128f;
        const float ReadoutHeight = 64f;
        const float BottomReserve = 148f;

        void FrameMap()
        {
            _framedWidth = Screen.width;
            _framedHeight = Screen.height;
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
        }

        static Transform Edge(string name, Transform parent, bool underTop, float lift, float height)
        {
            Transform bar = Bar(name, parent, underTop, lift, height);
            var image = bar.gameObject.AddComponent<Image>();
            image.color = new Color(0.08f, 0.07f, 0.06f, 0.94f);
            image.raycastTarget = false;
            return bar;
        }

        static Transform Column(string name, Transform parent, bool left)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(left ? 0f : 1f, 0f);
            rect.anchorMax = new Vector2(left ? 0f : 1f, 1f);
            rect.pivot = new Vector2(left ? 0f : 1f, 0.5f);
            float inset = (BottomReserve - (TopReserve + ReadoutHeight)) * 0.5f;
            rect.anchoredPosition = new Vector2(0f, inset);
            rect.sizeDelta = new Vector2(ColumnWidth, -(TopReserve + ReadoutHeight + BottomReserve));
            var image = go.AddComponent<Image>();
            image.color = new Color(0.08f, 0.07f, 0.06f, 0.94f);
            image.raycastTarget = false;
            var layout = go.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return go.transform;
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
            button.onClick.AddListener(action);
            var layout = go.AddComponent<LayoutElement>();
            layout.minHeight = 112f;
            layout.preferredHeight = 112f;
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
            if (TMP_Settings.defaultFontAsset != null)
                return TMP_Settings.defaultFontAsset;
            return Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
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
