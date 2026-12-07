using System;

namespace Umbral.Domain.Combat
{
    /// <summary>
    /// Distance-sampled course. Integer waypoints stay orthogonal and report tile centers.
    /// A world course uses the points as given, including the short steps of an angular road.
    /// </summary>
    public sealed class PathCourse
    {
        readonly double[] _x;
        readonly double[] _y;
        readonly double[] _start;
        readonly double _origin;

        public PathCourse(int[] x, int[] y)
        {
            if (x == null || y == null || x.Length != y.Length || x.Length < 2)
                throw new ArgumentException("A path needs at least two waypoints.");
            _x = new double[x.Length];
            _y = new double[y.Length];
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

            for (int i = 0; i < x.Length; i++)
            {
                _x[i] = x[i];
                _y[i] = y[i];
            }

            _origin = 0.5d;
            Length = length;
        }

        public PathCourse(double[] x, double[] y)
        {
            if (x == null || y == null || x.Length != y.Length || x.Length < 2)
                throw new ArgumentException("A path needs at least two waypoints.");
            _x = x;
            _y = y;
            _start = new double[x.Length];
            double length = 0d;
            for (int i = 1; i < x.Length; i++)
            {
                double dx = x[i] - x[i - 1];
                double dy = y[i] - y[i - 1];
                length += Math.Sqrt((dx * dx) + (dy * dy));
                _start[i] = length;
            }

            _origin = 0d;
            Length = length;
        }

        public double Length { get; }

        public void Sample(double distance, out double x, out double y)
        {
            if (distance <= 0d)
            {
                x = _x[0] + _origin;
                y = _y[0] + _origin;
                return;
            }

            if (distance >= Length)
            {
                x = _x[_x.Length - 1] + _origin;
                y = _y[_y.Length - 1] + _origin;
                return;
            }

            int segment = 1;
            while (segment < _start.Length - 1 && _start[segment] < distance)
                segment++;
            double span = _start[segment] - _start[segment - 1];
            double t = span <= 0d ? 0d : (distance - _start[segment - 1]) / span;
            double px = _x[segment - 1] + ((_x[segment] - _x[segment - 1]) * t);
            double py = _y[segment - 1] + ((_y[segment] - _y[segment - 1]) * t);
            x = px + _origin;
            y = py + _origin;
        }
    }
}
