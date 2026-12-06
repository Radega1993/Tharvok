using System;

namespace Umbral.Application.BattleSession
{
    public sealed class BattleClock
    {
        double _accumulator;

        public int Advance(Umbral.Domain.Combat.BattleSimulation simulation, double realSeconds, int maxTicks)
        {
            if (simulation == null || maxTicks <= 0)
                return 0;
            if (simulation.Paused
                || simulation.Phase == Umbral.Domain.Combat.BattlePhase.Victory
                || simulation.Phase == Umbral.Domain.Combat.BattlePhase.Defeat)
                return 0;
            if (realSeconds < 0d || double.IsNaN(realSeconds) || double.IsInfinity(realSeconds))
                return 0;

            int speed = simulation.Speed < 1 ? 1 : simulation.Speed;
            _accumulator += realSeconds * simulation.TickHz * speed;
            int steps = 0;
            while (_accumulator >= 1d && steps < maxTicks)
            {
                simulation.Tick();
                _accumulator -= 1d;
                steps++;
                if (simulation.Phase == Umbral.Domain.Combat.BattlePhase.Victory
                    || simulation.Phase == Umbral.Domain.Combat.BattlePhase.Defeat)
                    break;
            }

            return steps;
        }
    }
}
