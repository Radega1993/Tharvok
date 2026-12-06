using System;

namespace Umbral.Domain.Combat
{
    /// <summary>
    /// Orthogonal waypoint course. Positions are tile-center coordinates.
    /// </summary>
    public sealed class PathCourse
    {
        readonly int[] _x;
        readonly int[] _y;
        readonly double[] _start;

        public PathCourse(int[] x, int[] y)
        {
            if (x == null || y == null || x.Length != y.Length || x.Length < 2)
                throw new ArgumentException("A path needs at least two waypoints.");
            _x = x;
            _y = y;
            _start = new double[x.Length];
            double length = 0d;
            for (int i = 1; i < x.Length; i++)
            {
                int dx = x[i] - x[i - 1];
                int dy = y[i] - y[i - 1];
                if (dx != 0 && dy != 0)
                    throw new ArgumentException("Path segments must be orthogonal.");
                length += Math.Abs(dx) + Math.Abs(dy);
                _start[i] = length;
            }

            Length = length;
        }

        public double Length { get; }

        public void Sample(double distance, out double x, out double y)
        {
            if (distance <= 0d)
            {
                x = _x[0] + 0.5d;
                y = _y[0] + 0.5d;
                return;
            }

            if (distance >= Length)
            {
                x = _x[_x.Length - 1] + 0.5d;
                y = _y[_y.Length - 1] + 0.5d;
                return;
            }

            int segment = 1;
            while (segment < _start.Length - 1 && _start[segment] < distance)
                segment++;
            double span = _start[segment] - _start[segment - 1];
            double t = span <= 0d ? 0d : (distance - _start[segment - 1]) / span;
            double px = _x[segment - 1] + (_x[segment] - _x[segment - 1]) * t;
            double py = _y[segment - 1] + (_y[segment] - _y[segment - 1]) * t;
            x = px + 0.5d;
            y = py + 0.5d;
        }
    }
}
