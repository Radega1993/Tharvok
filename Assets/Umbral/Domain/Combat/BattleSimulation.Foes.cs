namespace Umbral.Domain.Combat
{
    public sealed partial class BattleSimulation
    {
        void TickFoes()
        {
            for (int i = 0; i < _alive.Count; i++)
            {
                EnemyRuntime enemy = _alive[i];
                enemy.AuraPhysical = 0d;
                enemy.AuraMagic = 0d;
                enemy.AuraSpeed = 1d;
            }

            for (int i = 0; i < _alive.Count; i++)
            {
                EnemyRuntime enemy = _alive[i];
                if (enemy.Hp <= 0d)
                    continue;
                AdvancePhase(enemy);
                AdvanceCycle(enemy);
                HealSelf(enemy);
                SummonAtHealth(enemy);
            }

            for (int i = 0; i < _alive.Count; i++)
                ProjectAura(_alive[i]);
            for (int i = 0; i < _alive.Count; i++)
            {
                PulseHeal(_alive[i]);
                PulseCleanse(_alive[i]);
            }
        }

        void PrepareFoe(EnemyRuntime enemy)
        {
            FoeTrait shield = Trait(enemy, "initialShield");
            if (shield != null && shield.Primary > 0d)
                enemy.Shield = BattleMath.RoundMilli(enemy.MaxHp * shield.Primary);
            FoeTrait heal = Trait(enemy, "healAura");
            if (heal != null)
                enemy.HealClock = TimeQuantizer.SecondsToTicks(heal.Primary);
            FoeTrait cleanse = Trait(enemy, "cleanseAura");
            if (cleanse != null)
                enemy.CleanseClock = TimeQuantizer.SecondsToTicks(cleanse.Primary);
        }

        void AdvancePhase(EnemyRuntime enemy)
        {
            if (enemy.PhaseFired || enemy.MaxHp <= 0d)
                return;
            FoeTrait phase = Trait(enemy, "hpPhase");
            if (phase == null)
                return;
            double fraction = enemy.Hp / enemy.MaxHp;
            bool crossed = phase.ThresholdInclusive ? fraction <= phase.Primary : fraction < phase.Primary;
            if (!crossed)
                return;
            enemy.PhaseFired = true;
            enemy.PhasePhysical = phase.Secondary;
            enemy.PhaseMagic = phase.Tertiary;
            if (phase.Quaternary > 0d)
                enemy.PhaseSpeed = phase.Quaternary;
        }

        void AdvanceCycle(EnemyRuntime enemy)
        {
            FoeTrait cycle = Trait(enemy, "resistanceCycle");
            if (cycle == null || cycle.PhasePhysical == null || cycle.PhasePhysical.Length == 0)
                return;
            enemy.CycleTick++;
            int span = TimeQuantizer.SecondsToTicks(cycle.Primary);
            if (span < 1)
                span = 1;
            int index = (enemy.CycleTick / span) % cycle.PhasePhysical.Length;
            enemy.PhasePhysical = cycle.PhasePhysical[index];
            enemy.PhaseMagic = index < cycle.PhaseMagic.Length ? cycle.PhaseMagic[index] : 0d;
            if (cycle.PhaseAir != null && index < cycle.PhaseAir.Length)
            {
                enemy.UseAirOverride = true;
                enemy.AirOverride = cycle.PhaseAir[index];
            }
        }

        void HealSelf(EnemyRuntime enemy)
        {
            FoeTrait heal = Trait(enemy, "selfHeal");
            if (heal == null || heal.Primary <= 0d || enemy.Hp >= enemy.MaxHp)
                return;
            double gain = enemy.MaxHp * heal.Primary / _rules.TickHz;
            enemy.Hp = BattleMath.RoundMilli(enemy.Hp + gain);
            if (enemy.Hp > enemy.MaxHp)
                enemy.Hp = enemy.MaxHp;
        }

        void SummonAtHealth(EnemyRuntime enemy)
        {
            FoeTrait summon = Trait(enemy, "summonAtHp");
            if (summon == null || summon.Marks == null || enemy.MaxHp <= 0d)
                return;
            double fraction = enemy.Hp / enemy.MaxHp;
            for (int i = 0; i < summon.Marks.Length && i < 8; i++)
            {
                int bit = 1 << i;
                if ((enemy.SummonMask & bit) != 0 || fraction > summon.Marks[i])
                    continue;
                enemy.SummonMask |= bit;
                int count = summon.Count < 1 ? 1 : summon.Count;
                for (int n = 0; n < count; n++)
                    Birth(enemy, summon.Primary, summon.Secondary, (int)summon.Tertiary, 0);
            }
        }

        void SpawnChildren(EnemyRuntime enemy)
        {
            FoeTrait split = Trait(enemy, "splitOnDeath");
            if (split == null)
                return;
            int count = split.Count < 1 ? 1 : split.Count;
            for (int i = 0; i < count; i++)
                Birth(enemy, split.Primary, enemy.Spec.SpeedTilesPerSecond * split.Secondary, (int)split.Tertiary, 0);
        }

        void Birth(EnemyRuntime parent, double hpFraction, double speed, int leak, int bounty)
        {
            if (_alive.Count >= _rules.MaxActiveEnemies)
                return;
            double hp = BattleMath.RoundMilli(parent.MaxHp * (hpFraction <= 0d ? 0.1d : hpFraction));
            if (hp < 1d)
                hp = 1d;
            var spec = new EnemySpec
            {
                Id = parent.Spec.Id + "_spawn",
                Hp = hp,
                SpeedTilesPerSecond = speed <= 0d ? parent.Spec.SpeedTilesPerSecond : speed,
                LeakDamage = leak < 0 ? 0 : leak,
                GoldReward = 0,
                Air = parent.Spec.Air
            };
            var child = new EnemyRuntime
            {
                Id = _nextEntity++,
                Spec = spec,
                Hp = hp,
                MaxHp = hp,
                Distance = parent.Distance,
                Bounty = bounty,
                SpeedScale = 1d
            };
            _alive.Add(child);
            _path.Sample(child.Distance, out double x, out double y);
            AddEvent(BattleEventKind.Spawned, child.Id, parent.Id, spec.Id, hp, x, y, 0d, 0d);
        }

        void ProjectAura(EnemyRuntime source)
        {
            if (source.Hp <= 0d)
                return;
            FoeTrait resist = Trait(source, "resistanceAura");
            if (resist != null)
                Paint(source, resist.Radius, resist.ExcludeSelf, false, other =>
                {
                    if (resist.Primary > other.AuraPhysical)
                        other.AuraPhysical = resist.Primary;
                    if (resist.Secondary > other.AuraMagic)
                        other.AuraMagic = resist.Secondary;
                });
            FoeTrait speed = Trait(source, "speedAura");
            if (speed != null)
                Paint(source, speed.Radius, speed.ExcludeSelf, speed.ExcludeBosses, other =>
                {
                    if (speed.Primary > other.AuraSpeed)
                        other.AuraSpeed = speed.Primary;
                });
        }

        void PulseHeal(EnemyRuntime source)
        {
            FoeTrait heal = Trait(source, "healAura");
            if (heal == null || source.Hp <= 0d)
                return;
            if (source.HealClock > 0)
            {
                source.HealClock--;
                return;
            }

            int tended = 0;
            Paint(source, heal.Radius, heal.ExcludeSelf, false, other =>
            {
                if (tended >= heal.Count || other.Hp >= other.MaxHp)
                    return;
                other.Hp = BattleMath.RoundMilli(other.Hp + other.MaxHp * heal.Secondary);
                if (other.Hp > other.MaxHp)
                    other.Hp = other.MaxHp;
                tended++;
            });
            int again = TimeQuantizer.SecondsToTicks(heal.Primary);
            source.HealClock = again < 1 ? 1 : again;
        }

        void PulseCleanse(EnemyRuntime source)
        {
            FoeTrait cleanse = Trait(source, "cleanseAura");
            if (cleanse == null || source.Hp <= 0d)
                return;
            if (source.CleanseClock > 0)
            {
                source.CleanseClock--;
                return;
            }

            int tended = 0;
            int limit = cleanse.Limit < 1 ? 1 : cleanse.Limit;
            Paint(source, cleanse.Radius, false, false, other =>
            {
                if (tended >= cleanse.Count)
                    return;
                int removed = 0;
                if (other.SlowTicks > 0 && removed < limit)
                {
                    other.SlowTicks = 0;
                    removed++;
                }

                if (other.RootTicks > 0 && removed < limit)
                {
                    other.RootTicks = 0;
                    removed++;
                }

                if (other.VulnTicks > 0 && removed < limit)
                {
                    other.VulnTicks = 0;
                    removed++;
                }

                if (other.PhysShredTicks > 0 && removed < limit)
                {
                    other.PhysShredTicks = 0;
                    removed++;
                }

                if (other.MagicShredTicks > 0 && removed < limit)
                {
                    other.MagicShredTicks = 0;
                    removed++;
                }

                for (int d = 0; d < other.Dots.Length && removed < limit; d++)
                {
                    if (other.Dots[d] == null || !other.Dots[d].Active)
                        continue;
                    other.Dots[d].Active = false;
                    removed++;
                }

                if (removed > 0)
                    tended++;
            });
            int again = TimeQuantizer.SecondsToTicks(cleanse.Primary);
            source.CleanseClock = again < 1 ? 1 : again;
        }

        void Paint(EnemyRuntime source, double radius, bool excludeSelf, bool excludeBosses, System.Action<EnemyRuntime> apply)
        {
            if (apply == null || radius <= 0d)
                return;
            _path.Sample(source.Distance, out double sx, out double sy);
            double radiusSq = radius * radius;
            for (int i = 0; i < _alive.Count; i++)
            {
                EnemyRuntime other = _alive[i];
                if (other.Hp <= 0d)
                    continue;
                if (excludeSelf && other.Id == source.Id)
                    continue;
                if (excludeBosses && other.Spec.Boss)
                    continue;
                _path.Sample(other.Distance, out double ox, out double oy);
                double dx = ox - sx;
                double dy = oy - sy;
                if (other.Id != source.Id && dx * dx + dy * dy > radiusSq)
                    continue;
                apply(other);
            }
        }

        void CreditKill(EnemyRuntime enemy)
        {
            if (enemy.LastHitter <= 0)
                return;
            UnitRuntime unit = FindEntity(enemy.LastHitter);
            if (unit != null)
                unit.Kills++;
        }

        bool Concealed(EnemyRuntime enemy)
        {
            FoeTrait hidden = Trait(enemy, "hidden");
            FoeTrait alternating = Trait(enemy, "alternatingHidden");
            double reveal = hidden != null ? hidden.Primary : alternating != null ? alternating.Primary : -1d;
            if (reveal >= 0d && _path.Length > 0d && enemy.Distance / _path.Length >= reveal)
                return false;
            if (alternating != null)
            {
                int hide = TimeQuantizer.SecondsToTicks(alternating.HiddenSeconds);
                int show = TimeQuantizer.SecondsToTicks(alternating.VisibleSeconds);
                if (hide < 1)
                    hide = 1;
                if (show < 1)
                    show = 1;
                int span = hide + show;
                int cursor = TickCount % span;
                bool visible = alternating.StartHidden ? cursor >= hide : cursor < show;
                return !visible;
            }

            return hidden != null;
        }

        static bool AllEligible(EnemyRuntime enemy)
        {
            FoeTrait cycle = Trait(enemy, "resistanceCycle");
            return cycle != null && cycle.AllEligible;
        }

        double ControlSlowScale(EnemyRuntime enemy)
        {
            FoeTrait control = Trait(enemy, "controlResistance");
            if (control == null || control.Primary <= 0d)
                return 1d;
            return control.Primary;
        }

        bool RootBecomesSlow(EnemyRuntime enemy)
        {
            FoeTrait control = Trait(enemy, "controlResistance");
            return control != null && control.Secondary > 0d;
        }

        double BurnOf(EnemyRuntime enemy)
        {
            FoeTrait burn = Trait(enemy, "burnResistance");
            if (burn == null || burn.Primary <= 0d)
                return 1d;
            return burn.Primary;
        }

        double PhysicalResistOf(EnemyRuntime enemy)
        {
            double value = enemy.Spec.PhysicalResist + enemy.AuraPhysical + enemy.PhasePhysical;
            if (enemy.PhysShredTicks > 0)
                value -= enemy.PhysShred;
            return CapResist(value);
        }

        double MagicResistOf(EnemyRuntime enemy)
        {
            double value = enemy.Spec.MagicResist + enemy.AuraMagic + enemy.PhaseMagic;
            if (enemy.MagicShredTicks > 0)
                value -= enemy.MagicShred;
            return CapResist(value);
        }

        static double CapResist(double value)
        {
            if (value < 0d)
                return 0d;
            if (value > 0.90d)
                return 0.90d;
            return value;
        }

        static bool Flying(EnemyRuntime enemy)
        {
            return enemy.UseAirOverride ? enemy.AirOverride : enemy.Spec.Air;
        }

        static double ArmorOf(EnemyRuntime enemy)
        {
            return enemy.Spec.PhysicalResist + enemy.AuraPhysical + enemy.PhasePhysical;
        }

        static double WardOf(EnemyRuntime enemy)
        {
            return enemy.Spec.MagicResist + enemy.AuraMagic + enemy.PhaseMagic;
        }

        static bool Marked(EnemyRuntime enemy)
        {
            return enemy.Spec.Boss || enemy.Spec.Elite;
        }

        static FoeTrait Trait(EnemyRuntime enemy, string kind)
        {
            FoeTrait[] traits = enemy.Spec == null ? null : enemy.Spec.Traits;
            if (traits == null)
                return null;
            for (int i = 0; i < traits.Length; i++)
            {
                if (traits[i] != null && traits[i].Kind == kind)
                    return traits[i];
            }

            return null;
        }
    }
}
