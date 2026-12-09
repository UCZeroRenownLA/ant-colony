namespace AntColony.Simulation
{
    public enum Caste { Worker, Soldier }

    public enum FoodKind { Crumb, Seed, Sugar, Body, Carcass }

    /// <summary>Anything with a position on the yard. Yard units match the browser prototype's pixels (y grows downward).</summary>
    public abstract class Body
    {
        public float X;
        public float Y;
    }

    public sealed class Ant : Body
    {
        public int Id;
        public int Colony;
        public Caste Caste;
        public float Angle;
        public float Hp;
        public float MaxHp;

        public bool Carrying;
        public float CarryTime;

        public float ThinkTimer;
        public Ant Enemy;
        public FoodPile TargetFood;

        /// <summary>Seconds left following the Scout after a Rally.</summary>
        public float FollowTime;
        /// <summary>Seconds left marching on the enemy nest.</summary>
        public float MarchTime;

        /// <summary>Animation phase (leg cycle); advances with movement.</summary>
        public float Phase;
        public bool Fighting;
        public bool IsScout;
        public bool Dead;
    }

    public sealed class Nest : Body
    {
        public int Colony;
        public float Hp;
        public int Food;
    }

    public sealed class FoodPile : Body
    {
        public int Amount;
        public FoodKind Kind;
        /// <summary>Stable per-pile seed so views can scatter crumbs consistently.</summary>
        public int Seed;

        public bool Depleted => Amount <= 0;

        /// <summary>Pick-up radius; grows with the size of the pile.</summary>
        public float Radius => 3f + (float)System.Math.Sqrt(System.Math.Max(0, Amount)) * 1.6f;
    }

    public sealed class Spider : Body
    {
        public float Angle;
        public float Hp;
        public float MaxHp;
        public float Cooldown;
        public float Phase;
        public float ThinkTimer;
        public Ant Target;
    }
}
