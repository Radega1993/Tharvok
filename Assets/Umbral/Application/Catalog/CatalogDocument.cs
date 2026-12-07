using System.Collections.Generic;

namespace Umbral.Application.Catalog
{
    public sealed class CatalogDocument
    {
        public int SchemaVersion;
        public BalanceDefinition Balance;
        public List<UnitDefinition> Units = new List<UnitDefinition>();
        public List<EnemyDefinition> Enemies = new List<EnemyDefinition>();
        public List<RouteDefinition> Routes = new List<RouteDefinition>();
    }

    public sealed class BalanceDefinition
    {
        public int SchemaVersion;
        public int TickHz;
        public int MaxBattleTier;
        public List<double> BattleTierMultipliers = new List<double>();
        public List<double> BattleUpgradeCostMultipliers = new List<double>();
        public double SellRefundFraction;
        public int MaxPersistentRank;
        public double PersistentDamagePerRank;
        public int XpPerWave;
        public int XpRankBase;
        public int XpRankIncrement;
        public int MaxSpeedMultiplier;
        public double SlowCap;
        public double AuraCap;
        public double MinAttackIntervalSeconds;
        public int MaxActiveEnemies;
        public int MaxActiveProjectiles;
    }

    public sealed class UnitDefinition
    {
        public string Id;
        public string SourceCardId;
        public string Name;
        public string Race;
        public string ClassName;
        public string Portrait;
        public double DeployCost;
        public double Damage;
        public double IntervalSeconds;
        public double RangeTiles;
        public string DamageType;
        public bool TargetsAir;
        public string Effect;
        public double EffectMagnitude;
        public double EffectSeconds;
        public int UnlockAfterRoute;
        public string Sprite;
    }

    public sealed class EnemyDefinition
    {
        public string Id;
        public string Name;
        public double Hp;
        public double SpeedTilesPerSecond;
        public double PhysicalResist;
        public double MagicResist;
        public bool Air;
        public double GoldReward;
        public double LeakDamage;
        public string Sprite;
        public bool Boss;
        public bool Elite;
        public System.Collections.Generic.List<Umbral.Domain.Combat.FoeTrait> Traits = new System.Collections.Generic.List<Umbral.Domain.Combat.FoeTrait>();
    }

    public sealed class RouteDefinition
    {
        public string Id;
        public string Name;
        public int RouteIndex;
        public int Width;
        public int Height;
        public string Terrain;
        public List<GridPoint> Path = new List<GridPoint>();
        public List<SlotDefinition> Slots = new List<SlotDefinition>();
        public List<WaveDefinition> Waves = new List<WaveDefinition>();
        public int StartingGold;
        public int BaseHp;
        public int MaxDeployed;
        public int MaxRoster;
    }

    public sealed class GridPoint
    {
        public int X;
        public int Y;
    }

    public sealed class SlotDefinition
    {
        public string Id;
        public int X;
        public int Y;
    }

    public sealed class WaveDefinition
    {
        public int Number;
        public double HpMultiplier = 1d;
        public double SpeedMultiplier = 1d;
        public bool CeilHealth;
        public double ClearGold;
        public List<WaveGroupDefinition> Groups = new List<WaveGroupDefinition>();
    }

    public sealed class WaveGroupDefinition
    {
        public string EnemyId;
        public int Count;
        public double IntervalSeconds;
        public double StartSeconds;
        public int BountyGold = -1;
    }

    public sealed class AssetPresence
    {
        public bool RequireFiles;
        public HashSet<string> UnitSprites = new HashSet<string>();
        public HashSet<string> EnemySprites = new HashSet<string>();
        public HashSet<string> Portraits = new HashSet<string>();
        public HashSet<string> AudioIds = new HashSet<string>();
        public Dictionary<string, string> AudioErrors = new Dictionary<string, string>();
    }

    public sealed class CatalogReport
    {
        public readonly List<string> Errors = new List<string>();
        public bool IsValid => Errors.Count == 0;

        public void Add(string message)
        {
            Errors.Add(message);
        }
    }
}
