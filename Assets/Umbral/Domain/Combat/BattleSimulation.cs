using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Umbral.Domain.Content;

namespace Umbral.Domain.Combat
{
    /// <summary>
    /// Deterministic 20 Hz battle. Commands apply when accepted. Tick advances one fixed step.
    /// </summary>
    public sealed partial class BattleSimulation
    {
        readonly BattleRules _rules;
        readonly PathCourse _path;
        readonly SlotSpec[] _slots;
        readonly UnitSpec[] _units;
        readonly EnemySpec[] _enemies;
        readonly WaveSpec[] _waves;
        readonly string[] _roster;
        readonly List<UnitRuntime> _deployed = new List<UnitRuntime>();
        readonly List<EnemyRuntime> _alive = new List<EnemyRuntime>();
        readonly List<ScheduledSpawn> _spawns = new List<ScheduledSpawn>();
        readonly List<BattleEvent> _events = new List<BattleEvent>();
        readonly List<EnemyRuntime> _pick = new List<EnemyRuntime>();
        int _spawnCursor;
        int _nextEntity = 1;
        int _sequence;
        int _nextWave;
        int _currentWave = -1;

        public BattleSimulation(
            BattleRules rules,
            PathCourse path,
            SlotSpec[] slots,
            UnitSpec[] units,
            EnemySpec[] enemies,
            WaveSpec[] waves,
            string[] roster,
            int startingGold,
            double gateHp,
            int seed,
            string runId)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _path = path ?? throw new ArgumentNullException(nameof(path));
            _slots = slots ?? new SlotSpec[0];
            _units = units ?? new UnitSpec[0];
            _enemies = enemies ?? new EnemySpec[0];
            _waves = waves ?? new WaveSpec[0];
            _roster = roster ?? new string[0];
            Gold = startingGold;
            GateHp = BattleMath.RoundMilli(gateHp);
            Seed = seed;
            RunId = runId ?? string.Empty;
            Phase = BattlePhase.Preparing;
        }

        public int TickHz => _rules.TickHz;
        public int Seed { get; }
        public string RunId { get; }
        public int TickCount { get; private set; }
        public BattlePhase Phase { get; private set; }
        public bool Paused { get; private set; }
        public int Speed { get; private set; } = 1;
        public int SpeedCap { get; private set; } = 2;

        public void SetSpeedCap(int cap)
        {
            if (cap < 1)
                cap = 1;
            if (cap > 4)
                cap = 4;
            SpeedCap = cap;
            if (Speed > SpeedCap)
                Speed = SpeedCap;
        }
        public int Gold { get; private set; }
        public double GateHp { get; private set; }
        public int Kills { get; private set; }
        public int Leaks { get; private set; }
        public int WaveCount => _waves.Length;
        public int CurrentWaveNumber => _currentWave < 0 ? 0 : _waves[_currentWave].Number;
        public int NextWaveNumber => _nextWave >= 0 && _nextWave < _waves.Length ? _waves[_nextWave].Number : 0;
        public bool CanStartWave => Phase == BattlePhase.Preparing && _nextWave < _waves.Length;

        public SpawnGroupSpec[] CopyNextWave()
        {
            if (_nextWave < 0 || _nextWave >= _waves.Length || _waves[_nextWave] == null)
                return new SpawnGroupSpec[0];
            SpawnGroupSpec[] source = _waves[_nextWave].Groups ?? new SpawnGroupSpec[0];
            var copy = new SpawnGroupSpec[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                SpawnGroupSpec group = source[i];
                if (group == null)
                    continue;
                copy[i] = new SpawnGroupSpec
                {
                    EnemyId = group.EnemyId,
                    Count = group.Count,
                    IntervalSeconds = group.IntervalSeconds,
                    StartSeconds = group.StartSeconds
                };
            }

            return copy;
        }

        public int DeployedCount => _deployed.Count;
        public int AliveCount => _alive.Count;

        public CommandResult TryPlace(string unitId, string slotId)
        {
            BeginCommand();
            if (IsTerminal)
                return Reject(BattleReject.Terminal);
            if (Phase != BattlePhase.Preparing)
                return Reject(BattleReject.NotPreparing);
            UnitSpec spec = FindUnit(unitId);
            if (spec == null)
                return Reject(BattleReject.UnknownUnit);
            if (!InRoster(unitId))
                return Reject(BattleReject.NotInRoster);
            if (FindDeployed(unitId) != null)
                return Reject(BattleReject.AlreadyDeployed);
            SlotSpec slot = FindSlot(slotId);
            if (slot == null)
                return Reject(BattleReject.UnknownSlot);
            if (SlotTaken(slotId))
                return Reject(BattleReject.SlotOccupied);
            if (_deployed.Count >= _rules.MaxDeployed)
                return Reject(BattleReject.DeployedFull);
            if (Gold < spec.DeployCost)
                return Reject(BattleReject.CannotAfford);

            Gold -= spec.DeployCost;
            Place(spec, slot, unitId, spec.DeployCost, spec.DeployCost);
            return Accept();
        }

        public CommandResult TryPlaceOwned(string unitId, string slotId, string token)
        {
            BeginCommand();
            if (IsTerminal)
                return Reject(BattleReject.Terminal);
            if (Phase != BattlePhase.Preparing)
                return Reject(BattleReject.NotPreparing);
            UnitSpec spec = FindUnit(unitId);
            if (spec == null)
                return Reject(BattleReject.UnknownUnit);
            if (!InRoster(unitId))
                return Reject(BattleReject.NotInRoster);
            if (string.IsNullOrEmpty(token))
                token = unitId;
            if (FindDeployed(token) != null)
                return Reject(BattleReject.AlreadyDeployed);
            SlotSpec slot = FindSlot(slotId);
            if (slot == null)
                return Reject(BattleReject.UnknownSlot);
            if (SlotTaken(slotId))
                return Reject(BattleReject.SlotOccupied);
            if (_deployed.Count >= _rules.MaxDeployed)
                return Reject(BattleReject.DeployedFull);
            Place(spec, slot, token, 0, 0);
            return Accept();
        }

        public CommandResult TryPlaceHero(UnitSpec spec, string slotId, string token)
        {
            BeginCommand();
            if (IsTerminal)
                return Reject(BattleReject.Terminal);
            if (Phase != BattlePhase.Preparing)
                return Reject(BattleReject.NotPreparing);
            if (spec == null || string.IsNullOrEmpty(token))
                return Reject(BattleReject.UnknownUnit);
            if (FindDeployed(token) != null)
                return Reject(BattleReject.AlreadyDeployed);
            SlotSpec slot = FindSlot(slotId);
            if (slot == null)
                return Reject(BattleReject.UnknownSlot);
            if (SlotTaken(slotId))
                return Reject(BattleReject.SlotOccupied);
            if (_deployed.Count >= _rules.MaxDeployed)
                return Reject(BattleReject.DeployedFull);
            spec.PreparedStrike = true;
            Place(spec, slot, token, 0, 0);
            return Accept();
        }

        public void RetuneHero(string token, UnitSpec source)
        {
            UnitRuntime unit = FindDeployed(token);
            if (unit == null || source == null || unit.Spec == null || !unit.Spec.PreparedStrike)
                return;
            unit.Spec.Damage = source.Damage;
            unit.Spec.MagicDamage = source.MagicDamage;
            unit.Spec.RangeTiles = source.RangeTiles;
            unit.Spec.IntervalSeconds = source.IntervalSeconds;
            unit.Spec.DamageKind = source.DamageKind;
            unit.Spec.PreparedStrike = true;
        }

        void Place(UnitSpec spec, SlotSpec slot, string token, int cost, int invested)
        {
            var unit = new UnitRuntime
            {
                Id = _nextEntity++,
                Spec = spec,
                Token = token,
                SlotId = slot.Id,
                SlotX = slot.X,
                SlotY = slot.Y,
                Tier = 1,
                Rank = RankOf(spec.Id),
                Priority = spec.PrefersAir ? TargetPriority.Air : TargetPriority.First,
                PulseTicks = spec.HasKit && spec.Kit.Ability.PulseSeconds > 0d
                    ? TimeQuantizer.SecondsToTicks(spec.Kit.Ability.PulseSeconds)
                    : 0,
                Cooldown = 0,
                Level = 1,
                Invested = invested
            };
            _deployed.Add(unit);
            AddEvent(BattleEventKind.UnitPlaced, unit.Id, 0, spec.Id, cost, SlotX(unit), SlotY(unit), 0d, 0d);
        }

        public CommandResult TryUpgrade(int entityId)
        {
            BeginCommand();
            if (IsTerminal)
                return Reject(BattleReject.Terminal);
            if (Phase != BattlePhase.Preparing)
                return Reject(BattleReject.NotPreparing);
            UnitRuntime unit = FindEntity(entityId);
            if (unit == null)
                return Reject(BattleReject.UnknownEntity);
            if (IsSupport(unit.Spec))
                return Reject(BattleReject.SupportNoUpgrade);
            if (unit.Tier >= _rules.MaxBattleTier)
                return Reject(BattleReject.MaxTier);
            int cost = UpgradeCost(unit);
            if (Gold < cost)
                return Reject(BattleReject.CannotAfford);
            Gold -= cost;
            unit.Invested += cost;
            unit.Tier++;
            AddEvent(BattleEventKind.UnitUpgraded, unit.Id, 0, unit.Spec.Id, cost, SlotX(unit), SlotY(unit), 0d, 0d);
            return Accept();
        }

        public CommandResult TrySell(int entityId)
        {
            BeginCommand();
            if (IsTerminal)
                return Reject(BattleReject.Terminal);
            if (Phase != BattlePhase.Preparing)
                return Reject(BattleReject.NotPreparing);
            UnitRuntime unit = FindEntity(entityId);
            if (unit == null)
                return Reject(BattleReject.UnknownEntity);
            int refund = (int)Math.Floor(unit.Invested * _rules.SellRefundFraction);
            if (refund < 0)
                refund = 0;
            Gold += refund;
            _deployed.Remove(unit);
            AddEvent(BattleEventKind.UnitSold, unit.Id, 0, unit.Spec.Id, refund, SlotX(unit), SlotY(unit), 0d, 0d);
            return Accept();
        }

        public CommandResult TrySetPriority(int entityId, TargetPriority priority)
        {
            BeginCommand();
            if (IsTerminal)
                return Reject(BattleReject.Terminal);
            if (Phase != BattlePhase.Preparing)
                return Reject(BattleReject.NotPreparing);
            UnitRuntime unit = FindEntity(entityId);
            if (unit == null)
                return Reject(BattleReject.UnknownEntity);
            unit.Priority = priority;
            AddEvent(BattleEventKind.PriorityChanged, unit.Id, 0, priority.ToString(), 0d, SlotX(unit), SlotY(unit), 0d, 0d);
            return Accept();
        }

        public void ResumeAt(int waveNumber)
        {
            if (Phase != BattlePhase.Preparing || waveNumber <= 1)
                return;
            for (int i = 0; i < _waves.Length; i++)
            {
                if (_waves[i] != null && _waves[i].Number >= waveNumber)
                {
                    _nextWave = i;
                    return;
                }
            }

            _nextWave = _waves.Length;
        }

        public CommandResult TryStartWave()
        {
            BeginCommand();
            if (IsTerminal)
                return Reject(BattleReject.Terminal);
            if (Phase != BattlePhase.Preparing)
                return Reject(BattleReject.NotPreparing);
            if (_nextWave >= _waves.Length)
                return Reject(BattleReject.NoWaves);

            WaveSpec wave = _waves[_nextWave];
            _currentWave = _nextWave;
            _nextWave++;
            Phase = BattlePhase.Running;
            BuildSpawns(wave);
            AddEvent(BattleEventKind.WaveStarted, 0, 0, wave.Number.ToString(CultureInfo.InvariantCulture), 0d, 0d, 0d, 0d, 0d);
            return Accept();
        }

        public CommandResult TryTogglePause()
        {
            BeginCommand();
            if (IsTerminal)
                return Reject(BattleReject.Terminal);
            Paused = !Paused;
            return Accept();
        }

        public CommandResult TrySetSpeed(int speed)
        {
            BeginCommand();
            if (IsTerminal)
                return Reject(BattleReject.Terminal);
            if (speed < 1 || speed > SpeedCap)
                return Reject(BattleReject.BadSpeed);
            Speed = speed;
            return Accept();
        }

        public CommandResult TryMove(int entityId, string slotId)
        {
            BeginCommand();
            if (IsTerminal)
                return Reject(BattleReject.Terminal);
            if (Phase != BattlePhase.Preparing && Phase != BattlePhase.Running)
                return Reject(BattleReject.NotPreparing);
            UnitRuntime unit = FindEntity(entityId);
            if (unit == null)
                return Reject(BattleReject.UnknownEntity);
            SlotSpec slot = FindSlot(slotId);
            if (slot == null)
                return Reject(BattleReject.UnknownSlot);
            if (unit.SlotId == slot.Id)
                return Accept();
            for (int i = 0; i < _deployed.Count; i++)
            {
                if (_deployed[i].SlotId == slot.Id)
                    return Reject(BattleReject.SlotOccupied);
            }

            unit.SlotId = slot.Id;
            unit.SlotX = slot.X;
            unit.SlotY = slot.Y;
            if (Phase == BattlePhase.Running)
            {
                int pause = TimeQuantizer.SecondsToTicks(0.75d);
                if (unit.Cooldown < pause)
                    unit.Cooldown = pause;
            }

            AddEvent(BattleEventKind.UnitMoved, unit.Id, 0, unit.Spec.Id, 0d, SlotX(unit), SlotY(unit), 0d, 0d);
            return Accept();
        }

        public void SetHeld(int entityId, bool held)
        {
            UnitRuntime unit = FindEntity(entityId);
            if (unit == null)
                return;
            unit.Held = held;
        }

        public void SetLevel(string key, int level)
        {
            if (string.IsNullOrEmpty(key))
                return;
            if (level < 1)
                level = 1;
            for (int i = 0; i < _deployed.Count; i++)
            {
                UnitRuntime unit = _deployed[i];
                bool roster = unit.Token == unit.Spec.Id && unit.Spec.Id == key;
                if (unit.Token == key || roster)
                    unit.Level = level;
            }
        }

        public void SetRank(string unitId, int rank)
        {
            if (string.IsNullOrEmpty(unitId))
                return;
            _ranks[unitId] = rank < 1 ? 1 : rank;
        }

        readonly Dictionary<string, int> _ranks = new Dictionary<string, int>();

        public int RankOf(string unitId)
        {
            if (!string.IsNullOrEmpty(unitId) && _ranks.TryGetValue(unitId, out int rank))
                return rank < 1 ? 1 : rank;
            return 1;
        }

        public void Tick()
        {
            if (Paused || IsTerminal)
                return;

            _events.Clear();
            TickCount++;
            SpawnDue();
            TickFoes();
            TickDots();
            TickPulses();
            AttackAll();
            ResolveDeaths();
            MoveAlive();
            ResolveLeaks();
            ResolveWaveEnd();
        }

        public string Digest()
        {
            var text = new StringBuilder();
            text.Append("t=").Append(TickCount.ToString(CultureInfo.InvariantCulture));
            text.Append(";p=").Append((int)Phase);
            text.Append(";g=").Append(Gold.ToString(CultureInfo.InvariantCulture));
            text.Append(";h=").Append(BattleMath.Milli(GateHp).ToString(CultureInfo.InvariantCulture));
            text.Append(";w=").Append(_currentWave.ToString(CultureInfo.InvariantCulture));
            text.Append(";n=").Append(_nextWave.ToString(CultureInfo.InvariantCulture));
            text.Append(";s=").Append(_spawnCursor.ToString(CultureInfo.InvariantCulture));
            text.Append("|u:");
            for (int i = 0; i < _deployed.Count; i++)
            {
                UnitRuntime unit = _deployed[i];
                text.Append(unit.Id).Append(',').Append(unit.SlotId).Append(',').Append(unit.Tier)
                    .Append(',').Append(unit.Rank).Append(',').Append((int)unit.Priority)
                    .Append(',').Append(unit.Cooldown).Append(',').Append(unit.Invested).Append(';');
            }

            text.Append("|e:");
            for (int i = 0; i < _alive.Count; i++)
            {
                EnemyRuntime enemy = _alive[i];
                text.Append(enemy.Id).Append(',').Append(enemy.Spec.Id)
                    .Append(',').Append(BattleMath.Milli(enemy.Hp).ToString(CultureInfo.InvariantCulture))
                    .Append(',').Append(BattleMath.Milli(enemy.Distance).ToString(CultureInfo.InvariantCulture))
                    .Append(',').Append(enemy.SlowTicks)
                    .Append(',').Append(BattleMath.Milli(enemy.SlowFraction).ToString(CultureInfo.InvariantCulture))
                    .Append(';');
            }

            return text.ToString();
        }

        public UnitView[] CopyUnits()
        {
            var views = new UnitView[_deployed.Count];
            for (int i = 0; i < _deployed.Count; i++)
            {
                UnitRuntime unit = _deployed[i];
                views[i] = new UnitView
                {
                    EntityId = unit.Id,
                    UnitId = unit.Spec.Id,
                    SlotId = unit.SlotId,
                    SlotX = unit.SlotX,
                    SlotY = unit.SlotY,
                    Tier = unit.Tier,
                    Rank = unit.Rank,
                    Priority = unit.Priority,
                    RangeTiles = unit.Spec.RangeTiles,
                    WorldX = SlotX(unit),
                    WorldY = SlotY(unit),
                    Invested = unit.Invested,
                    Token = unit.Token,
                    Level = unit.Level < 1 ? 1 : unit.Level,
                    CanUpgrade = !IsSupport(unit.Spec) && unit.Tier < _rules.MaxBattleTier,
                    DamageDone = unit.DamageDone,
                    Kills = unit.Kills,
                    TargetsAir = unit.Spec.TargetsAir
                };
            }

            return views;
        }

        public EnemyView[] CopyEnemies()
        {
            var views = new EnemyView[_alive.Count];
            for (int i = 0; i < _alive.Count; i++)
            {
                EnemyRuntime enemy = _alive[i];
                _path.Sample(enemy.Distance, out double x, out double y);
                views[i] = new EnemyView
                {
                    EntityId = enemy.Id,
                    EnemyId = enemy.Spec.Id,
                    Hp = enemy.Hp,
                    MaxHp = enemy.MaxHp,
                    Distance = enemy.Distance,
                    WorldX = x,
                    WorldY = y,
                    Air = enemy.Spec.Air
                };
            }

            return views;
        }

        public SlotSpec[] Slots => _slots;

        public BattleEvent[] ConsumeEvents()
        {
            var copy = _events.ToArray();
            _events.Clear();
            return copy;
        }

        public int UpgradeCostOf(int entityId)
        {
            UnitRuntime unit = FindEntity(entityId);
            if (unit == null || IsSupport(unit.Spec) || unit.Tier >= _rules.MaxBattleTier)
                return 0;
            return UpgradeCost(unit);
        }

        bool IsTerminal => Phase == BattlePhase.Victory || Phase == BattlePhase.Defeat;

        void BeginCommand()
        {
            _events.Clear();
        }

        CommandResult Accept()
        {
            _sequence++;
            BattleEvent[] events = _events.ToArray();
            _events.Clear();
            return new CommandResult
            {
                Accepted = true,
                Sequence = _sequence,
                Events = events
            };
        }

        CommandResult Reject(string reason)
        {
            _events.Clear();
            return new CommandResult { Accepted = false, Reason = reason, Events = new BattleEvent[0] };
        }

        void BuildSpawns(WaveSpec wave)
        {
            _spawns.Clear();
            _spawnCursor = 0;
            int origin = TickCount;
            var groups = wave.Groups ?? new SpawnGroupSpec[0];
            for (int g = 0; g < groups.Length; g++)
            {
                SpawnGroupSpec group = groups[g];
                EnemySpec spec = FindEnemy(group.EnemyId);
                if (spec == null)
                    throw new InvalidOperationException("Wave references unknown enemy '" + group.EnemyId + "'.");
                double speedScale = wave.SpeedMultiplier <= 0d ? 1d : wave.SpeedMultiplier;
                for (int n = 0; n < group.Count; n++)
                {
                    int offset = TimeQuantizer.SecondsToTicks(group.StartSeconds + n * group.IntervalSeconds);
                    double raw = spec.Hp * wave.HpMultiplier;
                    double hp = wave.CeilHealth
                        ? Math.Ceiling(raw - 1e-9d)
                        : BattleMath.RoundMilli(raw);
                    _spawns.Add(new ScheduledSpawn
                    {
                        Tick = origin + 1 + offset,
                        Group = g,
                        Ordinal = n,
                        Spec = spec,
                        Hp = hp,
                        Bounty = group.BountyGold,
                        SpeedScale = speedScale
                    });
                }
            }

            _spawns.Sort(CompareSpawns);
        }

        static int CompareSpawns(ScheduledSpawn a, ScheduledSpawn b)
        {
            int tick = a.Tick.CompareTo(b.Tick);
            if (tick != 0)
                return tick;
            int group = a.Group.CompareTo(b.Group);
            if (group != 0)
                return group;
            return a.Ordinal.CompareTo(b.Ordinal);
        }

        void SpawnDue()
        {
            while (_spawnCursor < _spawns.Count && _spawns[_spawnCursor].Tick <= TickCount)
            {
                ScheduledSpawn spawn = _spawns[_spawnCursor];
                _spawnCursor++;
                var enemy = new EnemyRuntime
                {
                    Id = _nextEntity++,
                    Spec = spawn.Spec,
                    Hp = spawn.Hp,
                    MaxHp = spawn.Hp,
                    Distance = 0d,
                    Bounty = spawn.Bounty,
                    SpeedScale = spawn.SpeedScale <= 0d ? 1d : spawn.SpeedScale
                };
                PrepareFoe(enemy);
                _alive.Add(enemy);
                _path.Sample(0d, out double x, out double y);
                AddEvent(BattleEventKind.Spawned, enemy.Id, 0, enemy.Spec.Id, enemy.Hp, x, y, 0d, 0d);
            }
        }

        void AttackAll()
        {
            var order = new int[_deployed.Count];
            for (int i = 0; i < _deployed.Count; i++)
                order[i] = i;
            Array.Sort(order, CompareUnitOrder);

            for (int i = 0; i < order.Length; i++)
            {
                UnitRuntime unit = _deployed[order[i]];
                if (unit.Held)
                    continue;
                if (unit.Cooldown > 0)
                    unit.Cooldown--;
                if (IsAura(unit.Spec) || (unit.Spec.PreparedStrike && unit.Spec.DamageKind == DamageKind.None))
                    continue;
                EnemyRuntime target = SelectTarget(unit);
                if (target == null || unit.Cooldown > 0)
                    continue;

                Strike(unit, target);
                unit.Cooldown = AttackIntervalTicks(unit);
            }
        }

        int CompareUnitOrder(int a, int b)
        {
            return _deployed[a].Id.CompareTo(_deployed[b].Id);
        }

        void Strike(UnitRuntime unit, EnemyRuntime target)
        {
            if (unit.Spec.HasKit)
            {
                StrikeKit(unit, target);
                unit.Cooldown = AttackIntervalTicks(unit);
                return;
            }

            _path.Sample(target.Distance, out double tx, out double ty);
            double amount = DamageAgainst(unit, target);
            ApplyDamage(target, amount);
            CreditStrike(unit, target, amount);
            AddEvent(BattleEventKind.Attacked, unit.Id, target.Id, unit.Spec.Id, amount, SlotX(unit), SlotY(unit), tx, ty);
            AddEvent(BattleEventKind.Damaged, target.Id, unit.Id, target.Spec.Id, amount, tx, ty, 0d, 0d);
            ApplyOnHit(unit, target);

            if (unit.Spec.Effect != UnitEffect.Splash || unit.Spec.EffectMagnitude <= 0d)
                return;

            double radius = unit.Spec.EffectMagnitude;
            double radiusSq = radius * radius;
            for (int i = 0; i < _alive.Count; i++)
            {
                EnemyRuntime other = _alive[i];
                if (other.Id == target.Id || other.Hp <= 0d || !CanTarget(unit, other))
                    continue;
                _path.Sample(other.Distance, out double ox, out double oy);
                double dx = ox - tx;
                double dy = oy - ty;
                if (dx * dx + dy * dy > radiusSq)
                    continue;
                double splash = DamageAgainst(unit, other);
                ApplyDamage(other, splash);
                CreditStrike(unit, other, splash);
                AddEvent(BattleEventKind.Damaged, other.Id, unit.Id, other.Spec.Id, splash, ox, oy, 0d, 0d);
            }
        }

        void ApplyOnHit(UnitRuntime unit, EnemyRuntime target)
        {
            if (unit.Spec.Effect != UnitEffect.Slow)
                return;
            ApplySlow(target, unit.Spec.EffectMagnitude, unit.Spec.EffectSeconds);
        }

        void ApplyDamage(EnemyRuntime enemy, double amount)
        {
            if (amount < 0d)
                amount = 0d;
            if (enemy.Shield > 0d && amount > 0d)
            {
                double absorbed = amount < enemy.Shield ? amount : enemy.Shield;
                enemy.Shield = BattleMath.RoundMilli(enemy.Shield - absorbed);
                amount -= absorbed;
            }

            double next = BattleMath.RoundMilli(enemy.Hp - amount);
            enemy.Hp = next < 0d ? 0d : next;
            SummonAtHealth(enemy);
        }

        void CreditStrike(UnitRuntime unit, EnemyRuntime enemy, double amount)
        {
            if (unit == null || enemy == null || amount <= 0d)
                return;
            unit.DamageDone = BattleMath.RoundMilli(unit.DamageDone + amount);
            enemy.LastHitter = unit.Id;
        }

        double DamageAgainst(UnitRuntime unit, EnemyRuntime enemy)
        {
            if (unit.Spec.DamageKind == DamageKind.None)
                return 0d;
            if (unit.Spec.PreparedStrike)
            {
                double auraOnly = 1d + DamageAuraFor(unit);
                double physical = unit.Spec.Damage * (1d - PhysicalResistOf(enemy));
                double magic = unit.Spec.MagicDamage * BurnOf(enemy) * (1d - MagicResistOf(enemy));
                return BattleMath.RoundMilli((physical + magic) * auraOnly);
            }

            double tier = TierMultiplier(unit.Tier);
            double rank = 1d + _rules.PersistentDamagePerRank * (unit.Rank - 1);
            int level = unit.Level < 1 ? 1 : unit.Level;
            double growth = 1d + (level - 1) * _rules.PersistentDamagePerRank;
            double aura = DamageAuraFor(unit);
            double resist = unit.Spec.DamageKind == DamageKind.Magic ? MagicResistOf(enemy) : PhysicalResistOf(enemy);
            double burn = unit.Spec.DamageKind == DamageKind.Magic ? BurnOf(enemy) : 1d;
            return BattleMath.RoundMilli(unit.Spec.Damage * tier * rank * growth * (1d + aura) * burn * (1d - resist));
        }

        double TierMultiplier(int tier)
        {
            int index = tier - 1;
            if (index < 0 || _rules.TierMultipliers == null || index >= _rules.TierMultipliers.Length)
                return 1d;
            return _rules.TierMultipliers[index];
        }

        double DamageAuraFor(UnitRuntime receiver)
        {
            double best = 0d;
            for (int i = 0; i < _deployed.Count; i++)
            {
                UnitRuntime aura = _deployed[i];
                if (aura.Id == receiver.Id || aura.Spec.Effect != UnitEffect.DamageAura)
                    continue;
                if (receiver.Spec.HasKit && !receiver.Spec.Kit.Attacks)
                    continue;
                if (!Within(receiver, aura))
                    continue;
                if (aura.Spec.EffectMagnitude > best)
                    best = aura.Spec.EffectMagnitude;
            }

            if (best > _rules.AuraCap)
                best = _rules.AuraCap;
            return best;
        }

        double HasteFor(UnitRuntime receiver)
        {
            double best = 0d;
            for (int i = 0; i < _deployed.Count; i++)
            {
                UnitRuntime aura = _deployed[i];
                if (aura.Id == receiver.Id || aura.Spec.Effect != UnitEffect.HasteAura)
                    continue;
                if (!Within(receiver, aura))
                    continue;
                if (aura.Spec.EffectMagnitude > best)
                    best = aura.Spec.EffectMagnitude;
            }

            if (best > _rules.AuraCap)
                best = _rules.AuraCap;
            return best;
        }

        static bool Within(UnitRuntime receiver, UnitRuntime aura)
        {
            double dx = (receiver.SlotX + 0.5d) - (aura.SlotX + 0.5d);
            double dy = (receiver.SlotY + 0.5d) - (aura.SlotY + 0.5d);
            double range = aura.Spec.RangeTiles;
            return dx * dx + dy * dy <= range * range;
        }

        int AttackIntervalTicks(UnitRuntime unit)
        {
            double seconds;
            if (unit.Spec.PreparedStrike && unit.Spec.BaseInterval > 0d)
            {
                double haste = unit.HasteTicks > 0 ? unit.HasteFraction : 0d;
                double aura = HasteFor(unit);
                if (aura > haste)
                    haste = aura;
                double cut = unit.Spec.CooldownCut + haste;
                if (cut < 0d)
                    cut = 0d;
                if (cut > 0.40d)
                    cut = 0.40d;
                seconds = unit.Spec.BaseInterval * (1d - cut);
                if (seconds < 0.35d)
                    seconds = 0.35d;
            }
            else
            {
                seconds = unit.Spec.IntervalSeconds * (1d - HasteFor(unit));
                if (seconds < _rules.MinAttackIntervalSeconds)
                    seconds = _rules.MinAttackIntervalSeconds;
            }

            int ticks = TimeQuantizer.SecondsToTicks(seconds);
            return ticks < 1 ? 1 : ticks;
        }

        void ApplySlow(EnemyRuntime target, double fraction, double seconds)
        {
            if (target == null || fraction <= 0d || seconds <= 0d)
                return;
            seconds *= ControlSlowScale(target);
            double cap = target.Spec != null && target.Spec.Boss ? 0.25d : _rules.SlowCap;
            if (fraction > cap)
                fraction = cap;
            if (target.SlowTicks > 0 && fraction <= target.SlowFraction)
                return;
            target.SlowFraction = fraction;
            target.SlowTicks = TimeQuantizer.SecondsToTicks(seconds);
        }

        EnemyRuntime SelectTarget(UnitRuntime unit)
        {
            EnemyRuntime best = null;
            double bestMetric = 0d;
            for (int i = 0; i < _alive.Count; i++)
            {
                EnemyRuntime enemy = _alive[i];
                if (enemy.Hp <= 0d || !CanTarget(unit, enemy))
                    continue;
                _path.Sample(enemy.Distance, out double x, out double y);
                double dx = x - SlotX(unit);
                double dy = y - SlotY(unit);
                double distSq = dx * dx + dy * dy;
                if (distSq > unit.Spec.RangeTiles * unit.Spec.RangeTiles)
                    continue;
                if (best == null || Prefer(unit.Priority, enemy, distSq, best, bestMetric))
                {
                    best = enemy;
                    bestMetric = distSq;
                }
            }

            return best;
        }

        static bool Prefer(TargetPriority priority, EnemyRuntime candidate, double candidateDistSq, EnemyRuntime best, double bestDistSq)
        {
            int cmp;
            switch (priority)
            {
                case TargetPriority.Last:
                    cmp = candidate.Distance.CompareTo(best.Distance);
                    break;
                case TargetPriority.Strongest:
                    cmp = best.Hp.CompareTo(candidate.Hp);
                    break;
                case TargetPriority.Nearest:
                    cmp = candidateDistSq.CompareTo(bestDistSq);
                    break;
                case TargetPriority.Air:
                    int air = (Flying(candidate) ? 0 : 1).CompareTo(Flying(best) ? 0 : 1);
                    cmp = air != 0 ? air : best.Distance.CompareTo(candidate.Distance);
                    break;
                case TargetPriority.Weakest:
                    cmp = candidate.Hp.CompareTo(best.Hp);
                    break;
                case TargetPriority.Armored:
                    cmp = ArmorOf(best).CompareTo(ArmorOf(candidate));
                    break;
                case TargetPriority.Warded:
                    cmp = WardOf(best).CompareTo(WardOf(candidate));
                    break;
                case TargetPriority.Elite:
                    int elite = (Marked(candidate) ? 0 : 1).CompareTo(Marked(best) ? 0 : 1);
                    cmp = elite != 0 ? elite : best.Distance.CompareTo(candidate.Distance);
                    break;
                default:
                    cmp = best.Distance.CompareTo(candidate.Distance);
                    break;
            }

            if (cmp == 0)
                cmp = candidate.Id.CompareTo(best.Id);
            return cmp < 0;
        }

        bool CanTarget(UnitRuntime unit, EnemyRuntime enemy)
        {
            if (Concealed(enemy))
                return false;
            bool flying = enemy.UseAirOverride ? enemy.AirOverride : enemy.Spec.Air;
            if (flying && !unit.Spec.TargetsAir && !AllEligible(enemy))
                return false;
            return true;
        }

        void ResolveDeaths()
        {
            for (int i = _alive.Count - 1; i >= 0; i--)
            {
                EnemyRuntime enemy = _alive[i];
                if (enemy.Hp > 0d || enemy.Settled)
                    continue;
                enemy.Settled = true;
                int bounty = enemy.Bounty >= 0 ? enemy.Bounty : enemy.Spec.GoldReward;
                Gold += bounty;
                Kills++;
                CreditKill(enemy);
                SpawnChildren(enemy);
                _path.Sample(enemy.Distance, out double x, out double y);
                AddEvent(BattleEventKind.Killed, enemy.Id, 0, enemy.Spec.Id, bounty, x, y, 0d, 0d);
                _alive.RemoveAt(i);
            }
        }

        void MoveAlive()
        {
            double stepScale = 1d / _rules.TickHz;
            for (int i = 0; i < _alive.Count; i++)
            {
                EnemyRuntime enemy = _alive[i];
            double slow = enemy.RootTicks > 0 ? 1d : enemy.SlowTicks > 0 ? enemy.SlowFraction : 0d;
            double phase = enemy.PhaseSpeed <= 0d ? 1d : enemy.PhaseSpeed;
            double haste = enemy.AuraSpeed <= 0d ? 1d : enemy.AuraSpeed;
            double speed = enemy.Spec.SpeedTilesPerSecond * enemy.SpeedScale * phase * haste * (1d - slow);
                enemy.Distance += speed * stepScale;
                if (enemy.SlowTicks > 0)
                    enemy.SlowTicks--;
            }
        }

        void ResolveLeaks()
        {
            for (int i = _alive.Count - 1; i >= 0; i--)
            {
                EnemyRuntime enemy = _alive[i];
                if (enemy.Distance < _path.Length || enemy.Settled)
                    continue;
                enemy.Settled = true;
                enemy.Distance = _path.Length;
                GateHp = BattleMath.RoundMilli(GateHp - enemy.Spec.LeakDamage);
                if (GateHp < 0d)
                    GateHp = 0d;
                Leaks++;
                _path.Sample(enemy.Distance, out double x, out double y);
                AddEvent(BattleEventKind.Leaked, enemy.Id, 0, enemy.Spec.Id, enemy.Spec.LeakDamage, x, y, 0d, 0d);
                _alive.RemoveAt(i);
            }

            if (GateHp <= 0d && Phase == BattlePhase.Running)
                EndRun(BattlePhase.Defeat);
        }

        void ResolveWaveEnd()
        {
            if (Phase != BattlePhase.Running)
                return;
            if (_spawnCursor < _spawns.Count || _alive.Count > 0)
                return;

            int clear = _waves[_currentWave].ClearGold;
            Gold += clear;
            AddEvent(BattleEventKind.WaveEnded, 0, 0, _waves[_currentWave].Number.ToString(CultureInfo.InvariantCulture), clear, 0d, 0d, 0d, 0d);
            if (GateHp <= 0d)
            {
                EndRun(BattlePhase.Defeat);
                return;
            }

            if (_nextWave >= _waves.Length)
                EndRun(BattlePhase.Victory);
            else
                Phase = BattlePhase.Preparing;
        }

        void EndRun(BattlePhase phase)
        {
            Phase = phase;
            Paused = false;
            AddEvent(BattleEventKind.RunEnded, 0, 0, phase.ToString(), GateHp, 0d, 0d, 0d, 0d);
        }

        int UpgradeCost(UnitRuntime unit)
        {
            int index = unit.Tier - 1;
            double multiplier = 1d;
            if (_rules.UpgradeCostMultipliers != null && index >= 0 && index < _rules.UpgradeCostMultipliers.Length)
                multiplier = _rules.UpgradeCostMultipliers[index];
            return (int)Math.Ceiling(unit.Spec.DeployCost * multiplier - 1e-9d);
        }

        static bool IsSupport(UnitSpec spec)
        {
            return spec.Effect == UnitEffect.HasteAura || spec.Effect == UnitEffect.DamageAura || spec.Damage <= 0d;
        }

        static bool IsAura(UnitSpec spec)
        {
            return spec.Effect == UnitEffect.HasteAura || spec.Effect == UnitEffect.DamageAura;
        }

        static double SlotX(UnitRuntime unit)
        {
            return unit.SlotX + 0.5d;
        }

        static double SlotY(UnitRuntime unit)
        {
            return unit.SlotY + 0.5d;
        }

        UnitSpec FindUnit(string id)
        {
            for (int i = 0; i < _units.Length; i++)
            {
                if (_units[i].Id == id)
                    return _units[i];
            }

            return null;
        }

        EnemySpec FindEnemy(string id)
        {
            for (int i = 0; i < _enemies.Length; i++)
            {
                if (_enemies[i].Id == id)
                    return _enemies[i];
            }

            return null;
        }

        SlotSpec FindSlot(string id)
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i].Id == id)
                    return _slots[i];
            }

            return null;
        }

        bool InRoster(string id)
        {
            for (int i = 0; i < _roster.Length; i++)
            {
                if (_roster[i] == id)
                    return true;
            }

            return false;
        }

        bool SlotTaken(string slotId)
        {
            for (int i = 0; i < _deployed.Count; i++)
            {
                if (_deployed[i].SlotId == slotId)
                    return true;
            }

            return false;
        }

        UnitRuntime FindDeployed(string unitId)
        {
            for (int i = 0; i < _deployed.Count; i++)
            {
                string key = string.IsNullOrEmpty(_deployed[i].Token) ? _deployed[i].Spec.Id : _deployed[i].Token;
                if (key == unitId)
                    return _deployed[i];
            }

            return null;
        }

        UnitRuntime FindEntity(int entityId)
        {
            for (int i = 0; i < _deployed.Count; i++)
            {
                if (_deployed[i].Id == entityId)
                    return _deployed[i];
            }

            return null;
        }

        void AddEvent(BattleEventKind kind, int entityId, int otherId, string token, double amount, double x, double y, double otherX, double otherY)
        {
            _events.Add(new BattleEvent
            {
                Kind = kind,
                Tick = TickCount,
                EntityId = entityId,
                OtherId = otherId,
                Token = token,
                Amount = amount,
                X = x,
                Y = y,
                OtherX = otherX,
                OtherY = otherY
            });
        }

        sealed class UnitRuntime
        {
            public int Id;
            public UnitSpec Spec;
            public string Token;
            public string SlotId;
            public double SlotX;
            public double SlotY;
            public int Tier;
            public int Rank;
            public TargetPriority Priority;
            public int Cooldown;
            public bool Held;
            public int AttackCount;
            public int FollowUpLeft;
            public double FollowUpBonus;
            public int PulseTicks;
            public int HasteTicks;
            public double HasteFraction;
            public int Level = 1;
            public int Invested;
        public double DamageDone;
        public int Kills;
        public bool TargetsAir;
    }

        sealed class EnemyRuntime
        {
            public int Id;
            public EnemySpec Spec;
            public double Hp;
            public double MaxHp;
            public double Distance;
            public int SlowTicks;
            public double SlowFraction;
            public int RootTicks;
            public int VulnTicks;
            public double Vuln;
            public int PhysShredTicks;
            public double PhysShred;
            public int MagicShredTicks;
            public double MagicShred;
            public readonly DotRuntime[] Dots = new DotRuntime[3];
            public bool Settled;
            public int Bounty = -1;
            public double SpeedScale = 1d;
            public double Shield;
            public bool PhaseFired;
            public int SummonMask;
            public int HealClock;
            public int CleanseClock;
            public int CycleTick;
            public double AuraPhysical;
            public double AuraMagic;
            public double AuraSpeed = 1d;
            public double PhasePhysical;
            public double PhaseMagic;
            public double PhaseSpeed = 1d;
            public bool UseAirOverride;
            public bool AirOverride;
            public int LastHitter;
        }

        struct ScheduledSpawn
        {
            public int Tick;
            public int Group;
            public int Ordinal;
            public EnemySpec Spec;
            public double Hp;
            public int Bounty;
            public double SpeedScale;
        }
    }

    public struct UnitView
    {
        public int EntityId;
        public string UnitId;
        public string SlotId;
        public double SlotX;
        public double SlotY;
        public int Tier;
        public int Rank;
        public TargetPriority Priority;
        public double RangeTiles;
        public double WorldX;
        public double WorldY;
        public int Invested;
        public string Token;
        public int Level;
        public bool CanUpgrade;
        public double DamageDone;
        public int Kills;
        public bool TargetsAir;
    }

    public struct EnemyView
    {
        public int EntityId;
        public string EnemyId;
        public double Hp;
        public double MaxHp;
        public double Distance;
        public double WorldX;
        public double WorldY;
        public bool Air;
    }
}
