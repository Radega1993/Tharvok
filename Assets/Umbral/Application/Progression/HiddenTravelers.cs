using System.Collections.Generic;
using System.Globalization;
using Umbral.Domain.Progression;

namespace Umbral.Application.Progression
{
    /// <summary>
    /// The ten hidden travelers. Each one arrives once, costs nothing, and does not touch the tavern roll.
    /// </summary>
    public static class HiddenTravelers
    {
        public const string Forge = "forge";
        public const string Leaves = "leaves";
        public const string Peak = "peak";
        public const string Horizon = "horizon";
        public const string Shadow = "shadow";
        public const string Goblin = "goblin";
        public const string Ember = "ember";
        public const string Oath = "oath";
        public const string Warrior = "warrior";
        public const string Pack = "pack";
        public const int Total = 10;
        public const int Honor = 1;
        public const int Valor = 2;
        public const int Loyalty = 4;

        static readonly string[] Order =
        {
            Forge, Leaves, Peak, Horizon, Shadow, Goblin, Ember, Oath, Warrior, Pack
        };

        public static IList<string> Ids => Order;

        public static bool Has(ProfileState profile, string id)
        {
            if (profile == null || string.IsNullOrEmpty(id))
                return false;
            if (id == Goblin && profile.GoblinGift)
                return true;
            List<string> found = profile.Travelers;
            if (found == null)
                return false;
            for (int i = 0; i < found.Count; i++)
            {
                if (found[i] == id)
                    return true;
            }

            return false;
        }

        public static int Found(ProfileState profile)
        {
            if (profile == null)
                return 0;
            int count = 0;
            for (int i = 0; i < Order.Length; i++)
            {
                if (Has(profile, Order[i]))
                    count++;
            }

            return count;
        }

        public static bool TryGrant(ProfileState profile, string id)
        {
            if (profile == null || id == Goblin || !Known(id) || Has(profile, id))
                return false;
            if (!Sheet(id, out string race, out string name, out int level, out int physical, out int physicalGrowth, out int magic, out int magicGrowth))
                return false;
            if (profile.Heroes == null)
                profile.Heroes = new List<RecruitedHero>();
            if (profile.Travelers == null)
                profile.Travelers = new List<string>();
            TavernRules.Pace(race, out double cooldown, out double range);
            profile.Heroes.Add(new RecruitedHero
            {
                Id = "h" + profile.Heroes.Count.ToString(CultureInfo.InvariantCulture),
                Name = name,
                RaceId = race,
                Level = level,
                PhysicalBase = physical,
                PhysicalGrowth = physicalGrowth,
                MagicBase = magic,
                MagicGrowth = magicGrowth,
                CooldownSeconds = cooldown,
                RangeTiles = range
            });
            CompanyRoster.Offer(profile, profile.Heroes[profile.Heroes.Count - 1].Id);
            profile.Travelers.Add(id);
            if (Found(profile) >= Total)
                profile.TravelerTitle = true;
            return true;
        }

        public static void NoteGoblin(ProfileState profile)
        {
            if (profile != null && Found(profile) >= Total)
                profile.TravelerTitle = true;
        }

        public static bool ForgeMatches(double[] gaps)
        {
            if (gaps == null || gaps.Length != 4)
                return false;
            return Hit(gaps[0]) && Hit(gaps[1]) && Pause(gaps[2]) && Hit(gaps[3]);
        }

        public static int Advance(int step, int choice, int[] order)
        {
            if (order == null || order.Length == 0 || step < 0 || step >= order.Length)
                return 0;
            if (choice != order[step])
                return 0;
            return step + 1;
        }

        public static int[] RuneOrder => new[] { 0, 1, 2 };

        public static int[] BrazierOrder => new[] { 0, 1, 2, 0 };

        public static int[] OathOrder => new[] { 0, 1, 2 };

        public static bool TapPaw(ProfileState profile, int index)
        {
            if (profile == null || Has(profile, Shadow) || index != profile.TravelerPaw || index < 0 || index > 3)
                return false;
            profile.TravelerPaw = index + 1;
            return profile.TravelerPaw >= 4;
        }

        public static void NoteWord(ProfileState profile, string routeId)
        {
            if (profile == null || Has(profile, Oath))
                return;
            if (routeId == "pass")
                profile.TravelerWords |= Honor;
            else if (routeId == "forest")
                profile.TravelerWords |= Valor;
            else if (routeId == "ridge")
                profile.TravelerWords |= Loyalty;
        }

        public static bool WordsReady(ProfileState profile)
        {
            return profile != null && (profile.TravelerWords & 7) == 7;
        }

        public static bool WordKnown(ProfileState profile, string routeId)
        {
            if (profile == null)
                return false;
            if (routeId == "pass")
                return (profile.TravelerWords & Honor) != 0;
            if (routeId == "forest")
                return (profile.TravelerWords & Valor) != 0;
            if (routeId == "ridge")
                return (profile.TravelerWords & Loyalty) != 0;
            return false;
        }

        public static void NoteCheckpoint(ProfileState profile, string routeId, int wave)
        {
            if (profile == null || Has(profile, Warrior) || string.IsNullOrEmpty(routeId) || wave < 1)
                return;
            if (profile.TravelerFalls == null)
                profile.TravelerFalls = new List<string>();
            string prefix = FallKey(routeId, wave) + "=";
            for (int i = 0; i < profile.TravelerFalls.Count; i++)
            {
                string row = profile.TravelerFalls[i];
                if (row == null || !row.StartsWith(prefix, System.StringComparison.Ordinal))
                    continue;
                int count = 0;
                int.TryParse(row.Substring(prefix.Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out count);
                profile.TravelerFalls[i] = prefix + (count + 1).ToString(CultureInfo.InvariantCulture);
                return;
            }

            profile.TravelerFalls.Add(prefix + "1");
        }

        public static int Falls(ProfileState profile, string routeId, int wave)
        {
            if (profile == null || profile.TravelerFalls == null || string.IsNullOrEmpty(routeId) || wave < 1)
                return 0;
            string prefix = FallKey(routeId, wave) + "=";
            for (int i = 0; i < profile.TravelerFalls.Count; i++)
            {
                string row = profile.TravelerFalls[i];
                if (row == null || !row.StartsWith(prefix, System.StringComparison.Ordinal))
                    continue;
                int count;
                return int.TryParse(row.Substring(prefix.Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out count) ? count : 0;
            }

            return 0;
        }

        public static bool WarriorReady(ProfileState profile, string routeId, int wave)
        {
            return !Has(profile, Warrior) && Falls(profile, routeId, wave) >= 2;
        }

        public static int AdvancePeak(int streak, int company, bool moved, bool gateIntact, bool cleared)
        {
            if (!cleared || company > 3 || moved || !gateIntact)
                return 0;
            if (streak < 0)
                streak = 0;
            return streak + 1;
        }

        public static bool DistinctCompany(IList<string> races)
        {
            if (races == null || races.Count != 6)
                return false;
            for (int i = 0; i < races.Count; i++)
            {
                if (string.IsNullOrEmpty(races[i]) || !TavernRules.IsRace(races[i]))
                    return false;
                for (int j = 0; j < i; j++)
                {
                    if (races[j] == races[i])
                        return false;
                }
            }

            return true;
        }

        public static string NameOf(string id)
        {
            Sheet(id, out _, out string name, out _, out _, out _, out _, out _);
            return name ?? string.Empty;
        }

        static bool Hit(double gap)
        {
            return gap >= 0.05d && gap < 1d;
        }

        static bool Pause(double gap)
        {
            return gap >= 1d && gap <= 3d;
        }

        static string FallKey(string routeId, int wave)
        {
            return routeId + ":" + wave.ToString(CultureInfo.InvariantCulture);
        }

        static bool Known(string id)
        {
            for (int i = 0; i < Order.Length; i++)
            {
                if (Order[i] == id)
                    return true;
            }

            return false;
        }

        static bool Sheet(string id, out string race, out string name, out int level, out int physical, out int physicalGrowth, out int magic, out int magicGrowth)
        {
            race = string.Empty;
            name = string.Empty;
            level = 5;
            physical = 0;
            physicalGrowth = 0;
            magic = 0;
            magicGrowth = 0;
            switch (id)
            {
                case Forge:
                    race = "dwarf"; name = "Borgrin"; physical = 11; physicalGrowth = 2; magic = 3; magicGrowth = 1; return true;
                case Leaves:
                    race = "elf"; name = "Elthir"; physical = 8; physicalGrowth = 2; magic = 9; magicGrowth = 1; return true;
                case Peak:
                    race = "groshak"; name = "Thorgak"; level = 8; physical = 12; physicalGrowth = 3; magic = 5; magicGrowth = 1; return true;
                case Horizon:
                    race = "korax"; name = "Kra'Ven"; physical = 9; physicalGrowth = 1; magic = 6; magicGrowth = 2; return true;
                case Shadow:
                    race = "lincer"; name = "Shayra"; physical = 9; physicalGrowth = 1; magic = 7; magicGrowth = 2; return true;
                case Ember:
                    race = "draxxis"; name = "Zhar'Kaal"; level = 8; physical = 7; physicalGrowth = 2; magic = 10; magicGrowth = 2; return true;
                case Oath:
                    race = "human"; name = "Aldren"; physical = 8; physicalGrowth = 2; magic = 8; magicGrowth = 1; return true;
                case Warrior:
                    race = "orc"; name = "Gor'Mash"; physical = 12; physicalGrowth = 3; magic = 3; magicGrowth = 0; return true;
                case Pack:
                    race = "gnoll"; name = "Rakkar"; physical = 10; physicalGrowth = 2; magic = 5; magicGrowth = 1; return true;
                default:
                    return false;
            }
        }
    }
}
