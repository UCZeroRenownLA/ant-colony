using System;

namespace AntColony.Simulation
{
    /// <summary>Small math helpers. The simulation is engine-free so it can be unit tested and run headless.</summary>
    public static class SimMath
    {
        public const float Pi = (float)Math.PI;
        public const float Tau = Pi * 2f;

        public static float Dist(Body a, Body b) => Dist(a.X, a.Y, b.X, b.Y);

        public static float Dist(float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        public static float AngleTo(Body a, Body b) => AngleTo(a.X, a.Y, b.X, b.Y);

        public static float AngleTo(float ax, float ay, float bx, float by) => (float)Math.Atan2(by - ay, bx - ax);

        public static float WrapAngle(float a)
        {
            while (a > Pi) a -= Tau;
            while (a < -Pi) a += Tau;
            return a;
        }

        public static float Clamp(float v, float lo, float hi) => v < lo ? lo : (v > hi ? hi : v);
    }

    /// <summary>Seeded random source so matches can be replayed and tested.</summary>
    public sealed class SimRandom
    {
        readonly Random _random;

        public SimRandom(int seed) { _random = new Random(seed); }

        /// <summary>Uniform value in [0, 1).</summary>
        public float Value => (float)_random.NextDouble();

        /// <summary>Uniform value in [min, max).</summary>
        public float Range(float min, float max) => min + (float)_random.NextDouble() * (max - min);

        /// <summary>Integer in [0, max).</summary>
        public int Next(int max) => _random.Next(max);
    }
}
