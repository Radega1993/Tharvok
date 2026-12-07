using System.Collections.Generic;
using Umbral.Application.Catalog;
using Umbral.Domain.Combat;

namespace Umbral.Application.Content
{
    /// <summary>
    /// Copies the campaign effect objects onto foe traits. Points in the JSON are percentage points.
    /// </summary>
    public static class FoeTraitReader
    {
        public static List<FoeTrait> Read(JsonNode list)
        {
            var traits = new List<FoeTrait>();
            if (list == null || list.Array == null)
                return traits;
            for (int i = 0; i < list.Array.Count; i++)
            {
                JsonNode node = list.Array[i];
                if (node == null)
                    continue;
                string kind = Text(node, "kind");
                if (string.IsNullOrEmpty(kind))
                    continue;
                var trait = new FoeTrait { Kind = kind, Radius = Num(node, "radius"), ExcludeSelf = Bool(node, "excludeSelf"), ExcludeBosses = Bool(node, "excludeBosses") };
                if (kind == "resistanceAura")
                {
                    trait.Primary = Num(node, "rfPoints") / 100d;
                    trait.Secondary = Num(node, "rmPoints") / 100d;
                }
                else if (kind == "hidden" || kind == "alternatingHidden")
                {
                    trait.Primary = Num(node, "revealAtProgress");
                    trait.HiddenSeconds = Num(node, "hiddenSeconds");
                    trait.VisibleSeconds = Num(node, "visibleSeconds");
                    trait.StartHidden = Bool(node, "startHidden");
                }
                else if (kind == "selfHeal")
                    trait.Primary = Num(node, "fractionMaxHpPerSecond");
                else if (kind == "initialShield")
                    trait.Primary = Num(node, "fractionMaxHp");
                else if (kind == "splitOnDeath")
                {
                    trait.Count = Int(node, "count");
                    trait.Primary = Num(node, "childHpFraction");
                    trait.Secondary = Num(node, "childSpeedMultiplier");
                    trait.Tertiary = Num(node, "childGateDamage");
                }
                else if (kind == "cleanseAura")
                {
                    trait.Primary = Num(node, "intervalSeconds");
                    trait.Count = Int(node, "maxTargets");
                    trait.Limit = Int(node, "maxEffectsPerTarget");
                }
                else if (kind == "controlResistance")
                {
                    trait.Primary = Num(node, "slowDurationMultiplier");
                    trait.Secondary = Num(node, "rootBecomesSlow");
                }
                else if (kind == "hpPhase")
                {
                    trait.Primary = Num(node, "threshold");
                    trait.Secondary = Num(node, "rfPoints") / 100d;
                    trait.Tertiary = Num(node, "rmPoints") / 100d;
                    trait.Quaternary = Num(node, "speedMultiplier");
                    trait.ThresholdInclusive = !Has(node, "thresholdInclusive") || Bool(node, "thresholdInclusive");
                }
                else if (kind == "burnResistance")
                    trait.Primary = Num(node, "damageMultiplier");
                else if (kind == "healAura")
                {
                    trait.Primary = Num(node, "intervalSeconds");
                    trait.Count = Int(node, "maxTargets");
                    trait.Secondary = Num(node, "fractionTargetMaxHp");
                }
                else if (kind == "speedAura")
                    trait.Primary = Num(node, "multiplier");
                else if (kind == "summonAtHp")
                {
                    trait.Count = Int(node, "countPerThreshold");
                    trait.Primary = Num(node, "childHpFraction");
                    trait.Secondary = Num(node, "childBaseSpeed");
                    trait.Tertiary = Num(node, "childGateDamage");
                    trait.Marks = Numbers(node.Get("thresholds"));
                }
                else if (kind == "resistanceCycle")
                {
                    trait.Primary = Num(node, "phaseSeconds");
                    trait.WarningSeconds = Num(node, "warningSeconds");
                    trait.AllEligible = Bool(node, "allDefendersEligible");
                    ReadPhases(node.Get("phases"), trait);
                }

                traits.Add(trait);
            }

            return traits;
        }

        static void ReadPhases(JsonNode list, FoeTrait trait)
        {
            if (list == null || list.Array == null)
                return;
            trait.PhasePhysical = new double[list.Array.Count];
            trait.PhaseMagic = new double[list.Array.Count];
            trait.PhaseAir = new bool[list.Array.Count];
            for (int i = 0; i < list.Array.Count; i++)
            {
                JsonNode phase = list.Array[i];
                trait.PhasePhysical[i] = Num(phase, "rfPoints") / 100d;
                trait.PhaseMagic[i] = Num(phase, "rmPoints") / 100d;
                trait.PhaseAir[i] = Text(phase, "movement") == "air";
            }
        }

        static double[] Numbers(JsonNode list)
        {
            if (list == null || list.Array == null)
                return new double[0];
            var values = new double[list.Array.Count];
            for (int i = 0; i < list.Array.Count; i++)
                values[i] = list.Array[i] != null && list.Array[i].Kind == JsonKind.Number ? list.Array[i].Number : 0d;
            return values;
        }

        static bool Has(JsonNode node, string key)
        {
            return node != null && node.Get(key) != null;
        }

        static string Text(JsonNode node, string key)
        {
            JsonNode child = node == null ? null : node.Get(key);
            return child != null && child.Kind == JsonKind.String ? child.String ?? string.Empty : string.Empty;
        }

        static double Num(JsonNode node, string key)
        {
            JsonNode child = node == null ? null : node.Get(key);
            return child != null && child.Kind == JsonKind.Number ? child.Number : 0d;
        }

        static int Int(JsonNode node, string key)
        {
            return (int)Num(node, key);
        }

        static bool Bool(JsonNode node, string key)
        {
            JsonNode child = node == null ? null : node.Get(key);
            return child != null && child.Kind == JsonKind.Bool && child.Bool;
        }
    }
}
