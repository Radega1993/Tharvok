namespace Umbral.Domain.Content
{
    /// <summary>
    /// Which picture a recruit wears. The picture is not a stat.
    /// The sprite changes only after the class or branch is stored.
    /// </summary>
    public static class VisualVariant
    {
        public const string Base = "base";

        public static string Id(int level, string classId, string specializationId)
        {
            if (level >= V1Math.SpecializationLevel && !string.IsNullOrEmpty(specializationId))
                return specializationId;
            if (level >= V1Math.ClassLevel && !string.IsNullOrEmpty(classId))
                return classId;
            return Base;
        }
    }
}
