namespace Umbral.Domain.Content
{
    /// <summary>
    /// Picks the attack effect. A weapon decides the motion. Without one, the class does, and then the race.
    /// </summary>
    public static class AttackStyle
    {
        public const string Slash = "slash";
        public const string Projectile = "projectile";
        public const string Burn = "burn";
        public const string Shadow = "shadow";
        public const string Poison = "poison";
        public const string Aura = "aura";

        public static string Resolve(string raceId, string classId, string weaponSubtype)
        {
            if (IsSupport(classId))
                return Aura;
            if (IsRangedWeapon(weaponSubtype))
                return Projectile;
            if (IsMeleeWeapon(weaponSubtype))
                return Slash;
            if (IsMagicWeapon(weaponSubtype))
                return MagicFamily(classId, raceId);
            if (!string.IsNullOrEmpty(classId))
                return ClassFamily(classId);
            return RaceFamily(raceId);
        }

        public static bool IsMeleeWeapon(string subtype)
        {
            switch (subtype)
            {
                case "sword":
                case "dagger":
                case "axe":
                case "mace":
                case "hammer":
                case "scythe":
                case "spear":
                case "pike":
                case "halberd":
                case "trident":
                    return true;
                default:
                    return false;
            }
        }

        public static bool IsRangedWeapon(string subtype)
        {
            return subtype == "bow" || subtype == "crossbow" || subtype == "sling";
        }

        public static bool IsMagicWeapon(string subtype)
        {
            switch (subtype)
            {
                case "staff":
                case "grimoire":
                case "scepter":
                case "focus":
                case "orb":
                case "relic":
                    return true;
                default:
                    return false;
            }
        }

        static bool IsSupport(string classId)
        {
            return classId == "cleric" || Starts(classId, "cleric_");
        }

        static string MagicFamily(string classId, string raceId)
        {
            string family = ClassFamily(classId);
            if (family == Slash || family == Projectile || family == Aura)
                family = RaceFamily(raceId);
            if (family == Slash || family == Projectile)
                return Burn;
            return family;
        }

        static string ClassFamily(string classId)
        {
            if (string.IsNullOrEmpty(classId))
                return Slash;
            if (classId == "mage_frost")
                return Projectile;
            if (Starts(classId, "sentinel"))
                return Projectile;
            if (Starts(classId, "warlock") || Starts(classId, "necromancer"))
                return Shadow;
            if (Starts(classId, "druid"))
                return Poison;
            if (Starts(classId, "mage") || Starts(classId, "shaman"))
                return Burn;
            return Slash;
        }

        static string RaceFamily(string raceId)
        {
            if (raceId == "elf" || raceId == "korax" || raceId == "lincer")
                return Projectile;
            if (raceId == "goblin" || raceId == "draxxis")
                return Burn;
            return Slash;
        }

        static bool Starts(string value, string prefix)
        {
            return !string.IsNullOrEmpty(value) && value.StartsWith(prefix, System.StringComparison.Ordinal);
        }
    }
}
