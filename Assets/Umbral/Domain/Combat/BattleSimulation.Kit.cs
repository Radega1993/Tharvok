using Umbral.Domain.Content;

namespace Umbral.Domain.Combat
{
    /// <summary>
    /// Class kits from the catalog. Secondary hits, poison and pulses do not start another special.
    /// A radius left at 0 while the kit asks for extra targets uses 1.5 until balance fills the data.
    /// </summary>
    public sealed partial class BattleSimulation
    {
        public const double UnspecifiedExtraRadius = 1.5d;
        const double ResistCap = 0.90d;
        const double VulnCap = 0.25d;
        const double ShredCap = 0.25d;
        const double RootCapSeconds = 0.8d;
        const int DotEveryTicks = 10;

        void TickDots()
        {
            for (int i = 0; i < _alive.Count; i++)
            {
                EnemyRuntime enemy = _alive[i];
                if (enemy.RootTicks > 0)
                    enemy.RootTicks--;
                if (enemy.VulnTicks > 0)
                    enemy.VulnTicks--;
                if (enemy.PhysShredTicks > 0)
                    enemy.PhysShredTicks--;
                if (enemy.MagicShredTicks > 0)
                    enemy.MagicShredTicks--;
                TickPoison(enemy);
            }

            for (int i = 0; i < _deployed.Count; i++)
            {
                if (_deployed[i].HasteTicks > 0)
                    _deployed[i].HasteTicks--;
            }
        }

        void TickPoison(EnemyRuntime enemy)
        {
            if (enemy.Dots == null)
                return;
            for (int i = 0; i < enemy.Dots.Length; i++)
            {
                DotRuntime dot = enemy.Dots[i];
                if (dot == null || !dot.Active)
                    continue;
                dot.Life--;
                dot.Accrual++;
                if (dot.Accrual >= DotEveryTicks)
                {
                    dot.Accrual = 0;
                    double dealt = Mitigate(enemy, 0d, dot.PerTick);
                    ApplyDamage(enemy, dealt);
                    CreditStrike(FindEntity(dot.SourceId), enemy, dealt);
                    _path.Sample(enemy.Distance, out double x, out double y);
                    AddEvent(BattleEventKind.Damaged, enemy.Id, dot.SourceId, "dot", dealt, x, y, 0d, 0d);
                }

                if (dot.Life <= 0)
                    dot.Active = false;
            }
        }

        void TickPulses()
        {
            for (int i = 0; i < _deployed.Count; i++)
            {
                UnitRuntime unit = _deployed[i];
                if (!unit.Spec.HasKit || unit.Spec.Kit.Ability.PulseSeconds <= 0d)
                    continue;
                if (unit.PulseTicks > 0)
                {
                    unit.PulseTicks--;
                    continue;
                }

                FirePulse(unit);
                int again = TimeQuantizer.SecondsToTicks(unit.Spec.Kit.Ability.PulseSeconds);
                unit.PulseTicks = again < 1 ? 1 : again;
            }
        }

        void FirePulse(UnitRuntime unit)
        {
            AbilityNumbers ability = unit.Spec.Kit.Ability;
            AddEvent(BattleEventKind.Ability, unit.Id, 0, "pulse", ability.PulseHaste > 0d ? ability.PulseHaste : ability.PulseSlow, SlotX(unit), SlotY(unit), 0d, 0d);
            if (ability.PulseHaste > 0d)
            {
                int ticks = TimeQuantizer.SecondsToTicks(ability.PulseSeconds);
                for (int i = 0; i < _deployed.Count; i++)
                {
                    UnitRuntime ally = _deployed[i];
                    if (!CanReceiveAura(unit, ally))
                        continue;
                    if (ally.HasteTicks > 0 && ally.HasteFraction > ability.PulseHaste)
                        continue;
                    ally.HasteFraction = ability.PulseHaste;
                    ally.HasteTicks = ticks < 1 ? 1 : ticks;
                }
            }

            if (ability.PulseSlow > 0d && ability.PulseSlowCount > 0)
            {
                Collect(SlotX(unit), SlotY(unit), unit.Spec.RangeTiles, null, false, ability.PulseSlowCount);
                for (int i = 0; i < _pick.Count; i++)
                    ApplySlow(_pick[i], ability.PulseSlow, ability.PulseSeconds);
            }
        }

        void StrikeKit(UnitRuntime unit, EnemyRuntime target)
        {
            ClassNumbers kit = unit.Spec.Kit;
            AbilityNumbers ability = kit.Ability;
            unit.AttackCount++;
            bool trigger = kit.Attacks && ability.Every > 0 && unit.AttackCount % ability.Every == 0;
            double mul = 1d;
            if (unit.FollowUpLeft > 0)
            {
                mul *= 1d + unit.FollowUpBonus;
                unit.FollowUpLeft--;
            }

            if (trigger)
            {
                if (ability.Direct > 0d)
                    mul *= ability.Direct;
                if (ability.Crit > 1d)
                    mul *= ability.Crit;
                AddEvent(BattleEventKind.Ability, unit.Id, target.Id, kit.Id, unit.AttackCount, SlotX(unit), SlotY(unit), 0d, 0d);
            }

            double air = target.Spec.Air && kit.AirDamageBonus > 0d ? 1d + kit.AirDamageBonus : 1d;
            double aura = 1d + DamageAuraFor(unit);
            double rawPhys = unit.Spec.Damage * air * aura;
            double rawMag = unit.Spec.MagicDamage * air * aura;
            double fraction = target.MaxHp <= 0d ? 1d : target.Hp / target.MaxHp;
            double dealt = Mitigate(target, rawPhys * mul, rawMag * mul);
            if (trigger && ability.MagicFromStat > 0d)
                dealt = BattleMath.RoundMilli(dealt + Mitigate(target, 0d, unit.Spec.MagicStat * ability.MagicFromStat * aura));
            _path.Sample(target.Distance, out double tx, out double ty);
            ApplyDamage(target, dealt);
            CreditStrike(unit, target, dealt);
            bool execute = trigger && ability.ExecuteBelow > 0d && !target.Spec.Boss && fraction < ability.ExecuteBelow;
            if (execute)
                target.Hp = 0d;
            AddEvent(BattleEventKind.Attacked, unit.Id, target.Id, unit.Spec.Id, dealt, SlotX(unit), SlotY(unit), tx, ty);
            AddEvent(BattleEventKind.Damaged, target.Id, unit.Id, execute ? "execute" : target.Spec.Id, dealt, tx, ty, 0d, 0d);

            if (trigger)
                ApplyTrigger(unit, target, ability, rawPhys, rawMag, tx, ty);

            if (trigger && ability.FollowUpAttacks > 0)
            {
                unit.FollowUpLeft = ability.FollowUpAttacks;
                unit.FollowUpBonus = ability.FollowUpDamage;
            }
        }

        void ApplyTrigger(UnitRuntime unit, EnemyRuntime target, AbilityNumbers ability, double rawPhys, double rawMag, double tx, double ty)
        {
            double raw = rawPhys + rawMag;
            if (ability.Slow > 0d)
                ApplySlow(target, ability.Slow, ability.SlowSeconds);
            if (ability.RootSeconds > 0d)
                ApplyRoot(target, ability.RootSeconds);
            if (ability.Vulnerable > 0d)
                ApplyVuln(target, ability.Vulnerable, ability.VulnerableSeconds);
            if (ability.Shred > 0d)
                ApplyShred(target, ability.ShredKind, ability.Shred, ability.ShredSeconds);
            if (ability.Dot > 0d)
                ApplyDot(target, unit.Id, raw * ability.Dot, ability.DotSeconds);

            bool splash = ability.Splash > 0d && ability.SplashCount > 0 && (!ability.SplashIfAir || target.Spec.Air);
            if (splash)
                Splash(unit, target, rawPhys * ability.Splash, rawMag * ability.Splash, Radius(ability.SplashRadius, ability.SplashCount), ability.SplashCount);

            Spread(unit, target, ability.SlowExtra, Radius(ability.SlowRadius, ability.SlowExtra), enemy => ApplySlow(enemy, ability.Slow, ability.SlowSeconds));
            Spread(unit, target, ability.RootExtra, Radius(ability.RootRadius, ability.RootExtra), enemy => ApplyRoot(enemy, ability.RootSeconds));
            Spread(unit, target, ability.VulnerableExtra, Radius(ability.VulnerableRadius, ability.VulnerableExtra), enemy => ApplyVuln(enemy, ability.Vulnerable, ability.VulnerableSeconds));
            Spread(unit, target, ability.ShredExtra, Radius(ability.ShredRadius, ability.ShredExtra), enemy => ApplyShred(enemy, ability.ShredKind, ability.Shred, ability.ShredSeconds));
            Spread(unit, target, ability.DotExtra, Radius(ability.DotRadius, ability.DotExtra), enemy => ApplyDot(enemy, unit.Id, raw * ability.Dot, ability.DotSeconds));
            if (ability.MagicExtra > 0 && ability.MagicFromStat > 0d)
            {
                double pulse = unit.Spec.MagicStat * ability.MagicFromStat * (1d + DamageAuraFor(unit));
                double radius = ability.MagicRadius > 0d ? ability.MagicRadius : Radius(ability.SlowRadius, ability.MagicExtra);
                Spread(unit, target, ability.MagicExtra, radius, enemy =>
                {
                    double extra = Mitigate(enemy, 0d, pulse);
                    ApplyDamage(enemy, extra);
                    _path.Sample(enemy.Distance, out double x, out double y);
                    AddEvent(BattleEventKind.Damaged, enemy.Id, unit.Id, "magic", extra, x, y, 0d, 0d);
                });
            }

            if (target.Hp <= 0d && ability.OnKill > 0d && ability.OnKillCount > 0)
            {
                Collect(tx, ty, Radius(ability.OnKillRadius, ability.OnKillCount), target, false, ability.OnKillCount);
                for (int i = 0; i < _pick.Count; i++)
                {
                    EnemyRuntime other = _pick[i];
                    double extra = Mitigate(other, rawPhys * ability.OnKill, rawMag * ability.OnKill);
                    ApplyDamage(other, extra);
                    _path.Sample(other.Distance, out double x, out double y);
                    AddEvent(BattleEventKind.Damaged, other.Id, unit.Id, "onkill", extra, x, y, 0d, 0d);
                }
            }
        }

        void Splash(UnitRuntime unit, EnemyRuntime target, double phys, double mag, double radius, int count)
        {
            _path.Sample(target.Distance, out double tx, out double ty);
            Collect(tx, ty, radius, target, false, count);
            for (int i = 0; i < _pick.Count; i++)
            {
                EnemyRuntime other = _pick[i];
                double extra = Mitigate(other, phys, mag);
                ApplyDamage(other, extra);
                CreditStrike(unit, other, extra);
                _path.Sample(other.Distance, out double x, out double y);
                AddEvent(BattleEventKind.Damaged, other.Id, unit.Id, "splash", extra, x, y, 0d, 0d);
            }
        }

        void Spread(UnitRuntime unit, EnemyRuntime target, int count, double radius, System.Action<EnemyRuntime> apply)
        {
            if (count <= 0 || radius <= 0d || apply == null)
                return;
            _path.Sample(target.Distance, out double tx, out double ty);
            Collect(tx, ty, radius, target, false, count);
            for (int i = 0; i < _pick.Count; i++)
                apply(_pick[i]);
        }

        void Collect(double x, double y, double radius, EnemyRuntime exclude, bool airOnly, int limit)
        {
            _pick.Clear();
            if (limit <= 0 || radius <= 0d)
                return;
            double radiusSq = radius * radius;
            for (int i = 0; i < _alive.Count; i++)
            {
                EnemyRuntime enemy = _alive[i];
                if (enemy.Hp <= 0d || enemy.Settled || enemy == exclude || Concealed(enemy))
                    continue;
                bool flying = enemy.UseAirOverride ? enemy.AirOverride : enemy.Spec.Air;
                if (airOnly && !flying)
                    continue;
                _path.Sample(enemy.Distance, out double ex, out double ey);
                double dx = ex - x;
                double dy = ey - y;
                if (dx * dx + dy * dy > radiusSq)
                    continue;
                _pick.Add(enemy);
            }

            _pick.Sort(FurtherFirst);
            if (_pick.Count > limit)
                _pick.RemoveRange(limit, _pick.Count - limit);
        }

        static int FurtherFirst(EnemyRuntime a, EnemyRuntime b)
        {
            int cmp = b.Distance.CompareTo(a.Distance);
            if (cmp != 0)
                return cmp;
            return a.Id.CompareTo(b.Id);
        }

        static double Radius(double given, int count)
        {
            if (count <= 0)
                return 0d;
            return given > 0d ? given : UnspecifiedExtraRadius;
        }

        void ApplyRoot(EnemyRuntime target, double seconds)
        {
            if (target == null || seconds <= 0d)
                return;
            if (seconds > RootCapSeconds)
                seconds = RootCapSeconds;
            if (RootBecomesSlow(target))
            {
                ApplySlow(target, 0.25d, seconds);
                return;
            }

            if (target.Spec != null && target.Spec.Boss)
            {
                ApplySlow(target, 0.25d, seconds);
                return;
            }

            int ticks = TimeQuantizer.SecondsToTicks(seconds);
            if (ticks > target.RootTicks)
                target.RootTicks = ticks;
        }

        void ApplyVuln(EnemyRuntime target, double fraction, double seconds)
        {
            if (target == null || fraction <= 0d || seconds <= 0d)
                return;
            if (fraction > VulnCap)
                fraction = VulnCap;
            int ticks = TimeQuantizer.SecondsToTicks(seconds);
            if (target.VulnTicks > 0 && fraction < target.Vuln)
                return;
            if (target.VulnTicks >= ticks && fraction == target.Vuln)
                return;
            target.Vuln = fraction;
            target.VulnTicks = ticks;
        }

        void ApplyShred(EnemyRuntime target, string kind, double fraction, double seconds)
        {
            if (target == null || fraction <= 0d || seconds <= 0d)
                return;
            if (fraction > ShredCap)
                fraction = ShredCap;
            int ticks = TimeQuantizer.SecondsToTicks(seconds);
            bool magic = kind == "magic";
            double current = magic ? target.MagicShred : target.PhysShred;
            int left = magic ? target.MagicShredTicks : target.PhysShredTicks;
            if (left > 0 && fraction < current)
                return;
            if (left >= ticks && fraction == current)
                return;
            if (magic)
            {
                target.MagicShred = fraction;
                target.MagicShredTicks = ticks;
            }
            else
            {
                target.PhysShred = fraction;
                target.PhysShredTicks = ticks;
            }
        }

        void ApplyDot(EnemyRuntime target, int sourceId, double perSecond, double seconds)
        {
            if (target == null || perSecond <= 0d || seconds <= 0d)
                return;
            if (target.Dots == null)
                return;
            double perTick = perSecond * 0.5d;
            int life = TimeQuantizer.SecondsToTicks(seconds);
            int slot = -1;
            int weakest = 0;
            for (int i = 0; i < target.Dots.Length; i++)
            {
                DotRuntime dot = target.Dots[i];
                if (dot != null && dot.Active && dot.SourceId == sourceId)
                {
                    dot.PerTick = perTick;
                    dot.Life = life;
                    return;
                }

                if (dot == null || !dot.Active)
                    slot = i;
                else if (target.Dots[weakest] == null || !target.Dots[weakest].Active || dot.PerTick < target.Dots[weakest].PerTick)
                    weakest = i;
            }

            if (slot < 0)
                slot = weakest;
            if (target.Dots[slot] == null)
                target.Dots[slot] = new DotRuntime();
            DotRuntime next = target.Dots[slot];
            next.SourceId = sourceId;
            next.PerTick = perTick;
            next.Life = life;
            next.Accrual = 0;
            next.Active = true;
        }

        double Mitigate(EnemyRuntime enemy, double physical, double magic)
        {
            double vuln = enemy.VulnTicks > 0 ? enemy.Vuln : 0d;
            if (vuln > VulnCap)
                vuln = VulnCap;
            return BattleMath.RoundMilli((physical * (1d - PhysicalResistOf(enemy)) + magic * BurnOf(enemy) * (1d - MagicResistOf(enemy))) * (1d + vuln));
        }

        bool CanReceiveAura(UnitRuntime aura, UnitRuntime ally)
        {
            if (aura == null || ally == null || ally.Id == aura.Id)
                return false;
            if (ally.Spec.HasKit && !ally.Spec.Kit.Attacks)
                return false;
            if (ally.Spec.PreparedStrike && ally.Spec.DamageKind == DamageKind.None && ally.Spec.Damage <= 0d && ally.Spec.MagicDamage <= 0d)
                return false;
            return Within(ally, aura);
        }

        sealed class DotRuntime
        {
            public int SourceId;
            public double PerTick;
            public int Life;
            public int Accrual;
            public bool Active;
        }
    }
}
