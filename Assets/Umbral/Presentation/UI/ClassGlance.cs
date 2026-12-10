using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Umbral.Application.Content;
using Umbral.Domain.Content;

namespace Umbral.Presentation.UI
{
    /// <summary>
    /// What a class changes, shown before the player commits: damage kind, the passive, and one sentence for the ability.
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
            string kind = Attack(kit.Attack);
            if (kind.Length > 0)
            {
                if (text.Length > 0)
                    text.Insert(0, kind + " · ");
                else
                    text.Append(kind);
            }

            string ability = Ability(kit);
            if (ability.Length > 0)
            {
                if (text.Length > 0)
                    text.Append('\n');
                text.Append(ability);
            }

            return text.ToString();
        }

        static string Attack(string attack)
        {
            if (attack == "physical")
                return Loc.Get("ui.stat.physical");
            if (attack == "magic")
                return Loc.Get("ui.stat.magic");
            if (attack == "mixed")
                return Loc.Get("ui.kit.both");
            if (attack == "support")
                return Loc.Get("ui.company.support_dps");
            return string.Empty;
        }

        static string Ability(ClassNumbers kit)
        {
            AbilityNumbers ability = kit.Ability;
            var parts = new List<string>();
            if (ability.Direct > 1.001d)
                parts.Add(Format("ui.kit.direct", Num(ability.Direct)));
            if (ability.Crit > 1.001d)
                parts.Add(Format("ui.kit.crit", Num(ability.Crit)));
            if (ability.Splash > 0d)
            {
                string key = ability.SplashIfAir ? "ui.kit.splash_air" : "ui.kit.splash";
                parts.Add(Format(key, Percent(ability.Splash), Count(ability.SplashCount)));
            }

            if (ability.MagicFromStat > 0d)
            {
                parts.Add(ability.MagicExtra > 0
                    ? Format("ui.kit.magic_add_near", Percent(ability.MagicFromStat), Count(ability.MagicExtra))
                    : Format("ui.kit.magic_add", Percent(ability.MagicFromStat)));
            }

            if (ability.Dot > 0d)
            {
                parts.Add(ability.DotExtra > 0
                    ? Format("ui.kit.poison_near", Percent(ability.Dot), Seconds(ability.DotSeconds), Count(ability.DotExtra))
                    : Format("ui.kit.poison", Percent(ability.Dot), Seconds(ability.DotSeconds)));
            }

            if (ability.Vulnerable > 0d)
            {
                parts.Add(ability.VulnerableExtra > 0
                    ? Format("ui.kit.expose_near", Percent(ability.Vulnerable), Seconds(ability.VulnerableSeconds), Count(ability.VulnerableExtra))
                    : Format("ui.kit.expose", Percent(ability.Vulnerable), Seconds(ability.VulnerableSeconds)));
            }

            if (ability.RootSeconds > 0d)
            {
                parts.Add(ability.RootExtra > 0
                    ? Format("ui.kit.root_near", Seconds(ability.RootSeconds), Count(ability.RootExtra))
                    : Format("ui.kit.root", Seconds(ability.RootSeconds)));
            }

            if (ability.Slow > 0d)
            {
                parts.Add(ability.SlowExtra > 0
                    ? Format("ui.kit.slow_near", Percent(ability.Slow), Seconds(ability.SlowSeconds), Count(ability.SlowExtra))
                    : Format("ui.kit.slow", Percent(ability.Slow), Seconds(ability.SlowSeconds)));
            }

            if (ability.Shred > 0d)
                parts.Add(Shred(ability));
            if (ability.ExecuteBelow > 0d)
                parts.Add(Format("ui.kit.execute", Percent(ability.ExecuteBelow)));
            if (ability.FollowUpAttacks > 0)
                parts.Add(Format("ui.kit.follow", Count(ability.FollowUpAttacks), Percent(ability.FollowUpDamage)));
            if (ability.OnKill > 0d)
                parts.Add(Format("ui.kit.onkill", Count(ability.OnKillCount), Percent(ability.OnKill)));

            string sentence = string.Empty;
            string body = Join(parts);
            if (ability.Every > 0 && body.Length > 0)
                sentence = Format("ui.kit.every_does", Count(ability.Every), body);
            else if (ability.PulseSeconds > 0d)
            {
                var pulse = new List<string>();
                if (ability.PulseHaste > 0d)
                    pulse.Add(Format("ui.kit.haste", Percent(ability.PulseHaste)));
                if (ability.PulseSlow > 0d)
                    pulse.Add(Format("ui.kit.pulse_slow", Percent(ability.PulseSlow), Count(ability.PulseSlowCount)));
                if (pulse.Count > 0)
                    sentence = Format("ui.kit.pulse_does", Seconds(ability.PulseSeconds), Join(pulse));
            }

            if (sentence.Length == 0)
            {
                if (!kit.PrioritizeAir)
                    return string.Empty;
                return kit.AirDamageBonus > 0d
                    ? Format("ui.kit.air_line", Percent(kit.AirDamageBonus))
                    : Loc.Get("ui.kit.air_only");
            }

            if (kit.PrioritizeAir)
            {
                sentence += kit.AirDamageBonus > 0d
                    ? Format("ui.kit.air_tail_bonus", Percent(kit.AirDamageBonus))
                    : Loc.Get("ui.kit.air_tail");
            }

            return sentence;
        }

        static string Shred(AbilityNumbers ability)
        {
            bool magic = ability.ShredKind == "magic";
            string points = Points(ability.Shred);
            string seconds = Seconds(ability.ShredSeconds);
            if (ability.ShredExtra > 0)
            {
                string key = magic ? "ui.kit.shred_magic_near" : "ui.kit.shred_physical_near";
                return Format(key, points, seconds, Count(ability.ShredExtra));
            }

            return Format(magic ? "ui.kit.shred_magic" : "ui.kit.shred_physical", points, seconds);
        }

        static string Join(List<string> parts)
        {
            if (parts.Count == 0)
                return string.Empty;
            if (parts.Count == 1)
                return parts[0];
            string and = Loc.Get("ui.kit.and");
            var text = new StringBuilder(parts[0]);
            for (int i = 1; i < parts.Count; i++)
            {
                text.Append(and);
                text.Append(parts[i]);
            }

            return text.ToString();
        }

        static string Format(string key, params object[] args)
        {
            return string.Format(CultureInfo.InvariantCulture, Loc.Get(key), args);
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

        static string Points(double value)
        {
            return (value * 100d).ToString("0.#", CultureInfo.InvariantCulture);
        }

        static string Seconds(double value)
        {
            return value.ToString("0.#", CultureInfo.InvariantCulture);
        }

        static string Num(double value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }

        static string Count(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        static string Signed(double value)
        {
            return value.ToString("+0.##;-0.##", CultureInfo.InvariantCulture);
        }
    }
}
