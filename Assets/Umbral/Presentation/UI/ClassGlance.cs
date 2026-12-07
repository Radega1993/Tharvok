using System.Globalization;
using System.Text;
using Umbral.Application.Content;
using Umbral.Domain.Content;

namespace Umbral.Presentation.UI
{
    /// <summary>
    /// One line of what a class changes, shown before the player commits.
    /// </summary>
    public static class ClassGlance
    {
        public static string Line(string classId)
        {
            if (!V1Content.IsLoaded || string.IsNullOrEmpty(classId))
                return string.Empty;
            return Line(V1Content.FindClass(classId));
        }

        public static string Line(ClassCard card)
        {
            if (card == null)
                return string.Empty;
            ClassNumbers kit = card.Numbers;
            bool english = Loc.Locale == Loc.English;
            var text = new StringBuilder();
            if (!kit.Attacks)
                Append(text, english ? "Does not strike" : "No golpea");
            if (kit.DamageBonus > 0d)
                Append(text, (english ? "Damage +" : "Daño +") + Percent(kit.DamageBonus));
            if (kit.CooldownReduction > 0d)
                Append(text, (english ? "Reload −" : "Recarga −") + Percent(kit.CooldownReduction));
            if (kit.RangeBonus != 0d)
                Append(text, (english ? "Range " : "Alcance ") + Signed(kit.RangeBonus));
            if (kit.AuraDamage > 0d)
                Append(text, (english ? "Aura +" : "Aura +") + Percent(kit.AuraDamage));
            if (kit.AuraRangeBonus != 0d)
                Append(text, (english ? "Aura range " : "Alcance de aura ") + Signed(kit.AuraRangeBonus));
            if (kit.PrioritizeAir)
                Append(text, english ? "Prefers air" : "Prioriza el aire");
            if (kit.AirDamageBonus > 0d)
                Append(text, (english ? "Air +" : "Aire +") + Percent(kit.AirDamageBonus));
            string trick = Trick(kit.Ability, english);
            if (trick.Length > 0)
                Append(text, trick);
            return text.ToString();
        }

        static string Trick(AbilityNumbers ability, bool english)
        {
            var text = new StringBuilder();
            if (ability.Every > 0)
                text.Append(english ? "Every " + ability.Every + ": " : "Cada " + ability.Every + ": ");
            if (ability.Direct > 1.001d)
                text.Append((english ? "hit ×" : "golpe ×") + ability.Direct.ToString("0.##", CultureInfo.InvariantCulture) + " ");
            if (ability.Splash > 0d)
                text.Append((english ? "splash " : "salpicadura ") + Percent(ability.Splash) + " ");
            if (ability.Slow > 0d)
                text.Append((english ? "slow " : "frena ") + Percent(ability.Slow) + " ");
            if (ability.Dot > 0d)
                text.Append((english ? "poison " : "veneno ") + Percent(ability.Dot) + " ");
            if (ability.Crit > 0d)
                text.Append((english ? "crit " : "crítico ") + Percent(ability.Crit) + " ");
            if (ability.ExecuteBelow > 0d)
                text.Append((english ? "execute " : "remata ") + Percent(ability.ExecuteBelow) + " ");
            if (ability.OnKill > 0d)
                text.Append(english ? "on kill " : "al matar ");
            if (ability.FollowUpAttacks > 0)
                text.Append(english ? "extra hits " : "golpes extra ");
            if (ability.Shred > 0d)
                text.Append(english ? "shred " : "rasga ");
            if (ability.Vulnerable > 0d)
                text.Append(english ? "expose " : "expone ");
            if (ability.RootSeconds > 0d)
                text.Append(english ? "root " : "raíces ");
            if (ability.MagicFromStat > 0d)
                text.Append(english ? "magic pulse " : "pulso mágico ");
            if (ability.PulseHaste > 0d || ability.PulseSlow > 0d || ability.PulseSeconds > 0d)
                text.Append(english ? "pulse " : "pulso ");
            return text.ToString().Trim();
        }

        static void Append(StringBuilder text, string piece)
        {
            if (text.Length > 0)
                text.Append(" · ");
            text.Append(piece);
        }

        static string Percent(double value)
        {
            return (value * 100d).ToString("0.#", CultureInfo.InvariantCulture) + "%";
        }

        static string Signed(double value)
        {
            return value.ToString("+0.##;-0.##", CultureInfo.InvariantCulture);
        }
    }
}
