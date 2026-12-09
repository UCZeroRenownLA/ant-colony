using System;

namespace AntColony.Simulation
{
    /// <summary>
    /// A coarse grid of scent strength, one layer per colony.
    /// Phase 1 adds more layers per colony (home, alarm) alongside the food trail.
    /// </summary>
    public sealed class PheromoneField
    {
        public readonly int Columns;
        public readonly int Rows;
        public readonly float CellSize;
        public readonly float Max;

        readonly float[][] _layers;

        public PheromoneField(int columns, int rows, float cellSize, int layers, float max)
        {
            Columns = columns;
            Rows = rows;
            CellSize = cellSize;
            Max = max;
            _layers = new float[layers][];
            for (int i = 0; i < layers; i++) _layers[i] = new float[columns * rows];
        }

        public int LayerCount => _layers.Length;

        public float[] Layer(int layer) => _layers[layer];

        public int Index(float x, float y)
        {
            int cx = (int)(x / CellSize);
            int cy = (int)(y / CellSize);
            if (cx < 0) cx = 0; else if (cx >= Columns) cx = Columns - 1;
            if (cy < 0) cy = 0; else if (cy >= Rows) cy = Rows - 1;
            return cy * Columns + cx;
        }

        public void Deposit(int layer, float x, float y, float amount)
        {
            float[] g = _layers[layer];
            int i = Index(x, y);
            g[i] = Math.Min(Max, g[i] + amount);
        }

        /// <summary>Scent at a point, or -1 outside the yard so ants steer away from edges.</summary>
        public float Sample(int layer, float x, float y)
        {
            if (x < 0 || y < 0 || x >= Columns * CellSize || y >= Rows * CellSize) return -1f;
            return _layers[layer][Index(x, y)];
        }

        public void Scale(float factor)
        {
            foreach (float[] g in _layers)
                for (int i = 0; i < g.Length; i++) g[i] *= factor;
        }

        public void Clear()
        {
            foreach (float[] g in _layers) Array.Clear(g, 0, g.Length);
        }
    }
}
