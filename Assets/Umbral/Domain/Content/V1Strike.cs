namespace Umbral.Domain.Content
{
    public struct AbilityNumbers
    {
        public int Every;
        public double Direct;
        public double Splash;
        public int SplashCount;
        public double SplashRadius;
        public bool SplashIfAir;
        public double Slow;
        public double SlowSeconds;
        public int SlowExtra;
        public double SlowRadius;
        public double RootSeconds;
        public int RootExtra;
        public double RootRadius;
        public double Vulnerable;
        public double VulnerableSeconds;
        public int VulnerableExtra;
        public double VulnerableRadius;
        public double Dot;
        public double DotSeconds;
        public int DotExtra;
        public double DotRadius;
        public double Shred;
        public string ShredKind;
        public double ShredSeconds;
        public int ShredExtra;
        public double ShredRadius;
        public double MagicFromStat;
        public int MagicExtra;
        public double MagicRadius;
        public double ExecuteBelow;
        public double Crit;
        public double OnKill;
        public int OnKillCount;
        public double OnKillRadius;
        public int FollowUpAttacks;
        public double FollowUpDamage;
        public double PulseSeconds;
        public double PulseHaste;
        public double PulseSlow;
        public int PulseSlowCount;
    }

    public struct ClassNumbers
    {
        public string Id;
        public int Rank;
        public string ParentId;
        public string Attack;
        public double DamageBonus;
        public double CooldownReduction;
        public double RangeBonus;
        public double AuraDamage;
        public double AuraRangeBonus;
        public bool PrioritizeAir;
        public double AirDamageBonus;
        public bool Attacks;
        public AbilityNumbers Ability;
    }

    public struct StrikePreview
    {
        public bool Triggers;
        public double DirectMultiplier;
        public double CritMultiplier;
        public bool Execute;
        public double SplashFraction;
        public int SplashCount;
        public double SplashRadius;
        public double Slow;
        public double SlowSeconds;
        public int SlowExtra;
        public double Dot;
        public double DotSeconds;
        public double MagicFromStat;
        public double OnKillFraction;
    }

    public static class V1Strike
    {
        public static StrikePreview Preview(ClassNumbers kit, int attackNumber, bool targetIsAir, double hpFraction, bool boss)
        {
            var preview = new StrikePreview { DirectMultiplier = 1d, CritMultiplier = 1d };
            AbilityNumbers ability = kit.Ability;
            if (!kit.Attacks || ability.Every <= 0 || attackNumber <= 0 || attackNumber % ability.Every != 0)
                return preview;
            preview.Triggers = true;
            if (ability.Direct > 0d)
                preview.DirectMultiplier = ability.Direct;
            if (ability.Crit > 0d)
                preview.CritMultiplier = ability.Crit;
            preview.Execute = ability.ExecuteBelow > 0d && !boss && hpFraction < ability.ExecuteBelow;
            bool splashOk = ability.Splash > 0d && (!ability.SplashIfAir || targetIsAir);
            if (splashOk)
            {
                preview.SplashFraction = ability.Splash;
                preview.SplashCount = ability.SplashCount;
                preview.SplashRadius = ability.SplashRadius;
            }

            preview.Slow = ability.Slow;
            preview.SlowSeconds = ability.SlowSeconds;
            preview.SlowExtra = ability.SlowExtra;
            preview.Dot = ability.Dot;
            preview.DotSeconds = ability.DotSeconds;
            preview.MagicFromStat = ability.MagicFromStat;
            preview.OnKillFraction = ability.OnKill;
            return preview;
        }
    }
}
