namespace Umbral.Domain.Combat
{
    public enum BattlePhase
    {
        Preparing = 0,
        Running = 1,
        Victory = 2,
        Defeat = 3
    }

    public enum DamageKind
    {
        None = 0,
        Physical = 1,
        Magic = 2
    }

    public enum UnitEffect
    {
        None = 0,
        Splash = 1,
        Slow = 2,
        HasteAura = 3,
        DamageAura = 4
    }

    public enum TargetPriority
    {
        First = 0,
        Last = 1,
        Strongest = 2,
        Nearest = 3,
        Air = 4,
        Weakest = 5,
        Armored = 6,
        Warded = 7,
        Elite = 8
    }

    public enum BattleEventKind
    {
        UnitPlaced,
        UnitSold,
        UnitUpgraded,
        PriorityChanged,
        WaveStarted,
        Spawned,
        Attacked,
        Damaged,
        Killed,
        Leaked,
        WaveEnded,
        RunEnded,
        UnitMoved,
        Ability
    }

    public static class BattleReject
    {
        public const string Terminal = "terminal";
        public const string NotPreparing = "not_preparing";
        public const string UnknownUnit = "unknown_unit";
        public const string NotInRoster = "not_in_roster";
        public const string AlreadyDeployed = "already_deployed";
        public const string UnknownSlot = "unknown_slot";
        public const string SlotOccupied = "slot_occupied";
        public const string CannotAfford = "cannot_afford";
        public const string DeployedFull = "deployed_full";
        public const string UnknownEntity = "unknown_entity";
        public const string MaxTier = "max_tier";
        public const string SupportNoUpgrade = "support_no_upgrade";
        public const string NoWaves = "no_waves";
        public const string BadSpeed = "bad_speed";
    }

    public sealed class BattleRules
    {
        public int TickHz = TimeQuantizer.TickHz;
        public double[] TierMultipliers = { 1d, 1.5d, 2.1d };
        public double[] UpgradeCostMultipliers = { 0.65d, 1.05d };
        public double SellRefundFraction = 0.65d;
        public double PersistentDamagePerRank = 0.03d;
        public double SlowCap = 0.5d;
        public double AuraCap = 0.25d;
        public double MinAttackIntervalSeconds = 0.2d;
        public int MaxActiveEnemies = 180;
        public int MaxDeployed = 8;
        public int MaxBattleTier = 3;
    }

    public sealed class UnitSpec
    {
        public string Id;
        public int DeployCost;
        public double Damage;
        public double IntervalSeconds;
        public double RangeTiles;
        public DamageKind DamageKind;
        public double MagicDamage;
        public bool PreparedStrike;
        public bool TargetsAir;
        public UnitEffect Effect;
        public double EffectMagnitude;
        public double EffectSeconds;
        public bool HasKit;
        public bool PrefersAir;
        public Umbral.Domain.Content.ClassNumbers Kit;
        public double MagicStat;
        public double BaseInterval;
        public double CooldownCut;
    }

    public sealed class EnemySpec
    {
        public string Id;
        public double Hp;
        public double SpeedTilesPerSecond;
        public double PhysicalResist;
        public double MagicResist;
        public bool Air;
        public int GoldReward;
        public int LeakDamage;
        public bool Boss;
        public bool Elite;
        public FoeTrait[] Traits = new FoeTrait[0];
    }

    public sealed class SlotSpec
    {
        public string Id;
        public double X;
        public double Y;
    }

    public sealed class WaveSpec
    {
        public int Number;
        public double HpMultiplier = 1d;
        public double SpeedMultiplier = 1d;
        public bool CeilHealth;
        public int ClearGold;
        public SpawnGroupSpec[] Groups = new SpawnGroupSpec[0];
    }

    public sealed class SpawnGroupSpec
    {
        public string EnemyId;
        public int Count;
        public double IntervalSeconds;
        public double StartSeconds;
        public int BountyGold = -1;
    }

    public sealed class BattleEvent
    {
        public BattleEventKind Kind;
        public int Tick;
        public int EntityId;
        public int OtherId;
        public string Token;
        public double Amount;
        public double X;
        public double Y;
        public double OtherX;
        public double OtherY;
    }

    public sealed class CommandResult
    {
        public bool Accepted;
        public string Reason;
        public int Sequence;
        public BattleEvent[] Events = new BattleEvent[0];
    }
}
