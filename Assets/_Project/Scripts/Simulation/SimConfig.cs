namespace AntColony.Simulation
{
    public sealed class CasteStats
    {
        public float Hp;
        public float Speed;
        public float Dps;
        public float Sense;

        public CasteStats(float hp, float speed, float dps, float sense)
        {
            Hp = hp; Speed = speed; Dps = dps; Sense = sense;
        }
    }

    /// <summary>
    /// Tunable numbers for one skirmish. Defaults reproduce the browser prototype.
    /// Phase 1 will expose these through a ScriptableObject in the Editor.
    /// </summary>
    public sealed class SimConfig
    {
        public float Width = 1200f;
        public float Height = 752f;
        public float CellSize = 8f;

        public CasteStats Worker = new CasteStats(10f, 40f, 3f, 26f);
        public CasteStats Soldier = new CasteStats(26f, 32f, 8f, 80f);

        public float ScoutSpeed = 62f;
        public float ScoutDps = 7f;

        public int ColonyCap = 110;
        public int HatchCost = 4;
        public float PlayerHatchInterval = 1.6f;
        public float RivalHatchInterval = 2.1f;

        public float NestMaxHp = 200f;
        public float NestRegen = 1.2f;
        public int StartFood = 16;
        public int StartAnts = 14;
        public int StartWorkers = 11;

        public float ScentMax = 6f;
        /// <summary>Fraction of scent left after one second.</summary>
        public float ScentKeepPerSecond = 0.95f;

        public float RallyRadius = 150f;
        public int RallyMax = 24;
        public float RallyDuration = 18f;
        public float MarchDuration = 45f;
        public float MarchCooldown = 30f;

        public float SpiderHp = 90f;
        public float SpiderBite = 22f;
        public float SpiderFirstArrival = 55f;
        public int MaxWildFood = 9;

        public int Columns => (int)(Width / CellSize);
        public int Rows => (int)(Height / CellSize);

        public CasteStats Stats(Caste caste) => caste == Caste.Soldier ? Soldier : Worker;
    }
}
