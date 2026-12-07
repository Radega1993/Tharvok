namespace Umbral.Domain.Combat
{
    /// <summary>
    /// One special rule copied from the campaign catalog. Unused numbers stay at zero.
    /// </summary>
    public sealed class FoeTrait
    {
        public string Kind = string.Empty;
        public double Primary;
        public double Secondary;
        public double Tertiary;
        public double Quaternary;
        public int Count;
        public int Limit;
        public double Radius;
        public bool ExcludeSelf;
        public bool ExcludeBosses;
        public bool StartHidden;
        public bool ThresholdInclusive = true;
        public bool AllEligible;
        public double WarningSeconds;
        public double HiddenSeconds;
        public double VisibleSeconds;
        public double[] Marks = new double[0];
        public double[] PhasePhysical = new double[0];
        public double[] PhaseMagic = new double[0];
        public bool[] PhaseAir = new bool[0];
    }
}
