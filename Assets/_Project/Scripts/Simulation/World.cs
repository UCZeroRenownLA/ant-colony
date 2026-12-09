using System;
using System.Collections.Generic;

namespace AntColony.Simulation
{
    /// <summary>
    /// One skirmish on one lawn: the black colony (the player's, index 0) against the red colony (index 1),
    /// plus a wandering spider. A straight port of the Backyard Colony browser prototype's rules.
    /// </summary>
    public sealed class World
    {
        public const int PlayerColony = 0;
        public const int RivalColony = 1;

        public readonly SimConfig Config;
        public readonly List<Ant> Ants = new List<Ant>();
        public readonly List<FoodPile> Food = new List<FoodPile>();
        public readonly Nest[] Nests = new Nest[2];
        public PheromoneField Scent { get; private set; }
        public Spider Spider { get; private set; }
        public Ant Scout { get; private set; }

        public float Clock { get; private set; }
        public bool Over { get; private set; }
        public bool PlayerWon { get; private set; }
        public float MarchCooldown { get; private set; }

        /// <summary>Share of new ants in the player's colony that hatch as soldiers (0..1).</summary>
        public float SoldierShare = 0.25f;

        /// <summary>Keyboard-style steering for the Scout, in yard axes (y down). Zero when idle.</summary>
        public float MoveX, MoveY;
        /// <summary>Optional point the Scout walks toward (mouse or touch held on the yard).</summary>
        public bool HasPointer;
        public float PointerX, PointerY;

        public event Action<string> Logged;
        public event Action<bool> Ended;

        SimRandom _rng;
        readonly float[] _hatchTimer = new float[2];
        float _rivalMarchTimer;
        float _spiderTimer;
        float _evapTimer;
        int _nextId;

        public World(SimConfig config, int seed)
        {
            Config = config ?? new SimConfig();
            NewGame(seed);
        }

        public void NewGame(int seed)
        {
            _rng = new SimRandom(seed);
            var c = Config;
            Nests[PlayerColony] = new Nest { X = 160, Y = 612, Hp = c.NestMaxHp, Food = c.StartFood, Colony = PlayerColony };
            Nests[RivalColony] = new Nest { X = 1040, Y = 140, Hp = c.NestMaxHp, Food = c.StartFood, Colony = RivalColony };
            Ants.Clear();
            Food.Clear();
            Scent = new PheromoneField(c.Columns, c.Rows, c.CellSize, 2, c.ScentMax);
            Spider = null;
            _spiderTimer = c.SpiderFirstArrival;
            _hatchTimer[0] = _hatchTimer[1] = 0f;
            _rivalMarchTimer = 150f;
            _evapTimer = 0f;
            MarchCooldown = 0f;
            Clock = 0f;
            Over = false;
            PlayerWon = false;
            _nextId = 0;

            for (int colony = 0; colony < 2; colony++)
                for (int i = 0; i < c.StartAnts; i++)
                    Spawn(colony, i < c.StartWorkers ? Caste.Worker : Caste.Soldier);

            Scout = Ants[0];
            Scout.IsScout = true;

            AddFood(420, 560, 30, FoodKind.Crumb);
            AddFood(780, 210, 30, FoodKind.Crumb);
            AddFood(600, 380, 45, FoodKind.Crumb);
            AddFood(300, 300, 25, FoodKind.Crumb);
            AddFood(900, 470, 25, FoodKind.Crumb);
            AddFood(620, 660, 20, FoodKind.Crumb);
            AddFood(560, 110, 20, FoodKind.Crumb);

            Log("A new colony stirs. Find food and lay a trail home.");
        }

        // ------------------------------------------------------------------ setup helpers

        public Ant Spawn(int colony, Caste caste)
        {
            Nest n = Nests[colony];
            CasteStats s = Config.Stats(caste);
            float a = _rng.Range(0, SimMath.Tau);
            var ant = new Ant
            {
                Id = _nextId++,
                X = n.X + (float)Math.Cos(a) * 8f,
                Y = n.Y + (float)Math.Sin(a) * 8f,
                Angle = a,
                Colony = colony,
                Caste = caste,
                Hp = s.Hp,
                MaxHp = s.Hp,
                ThinkTimer = _rng.Range(0, 0.3f),
                Phase = _rng.Range(0, 6f),
            };
            Ants.Add(ant);
            return ant;
        }

        public FoodPile AddFood(float x, float y, int amount, FoodKind kind)
        {
            var f = new FoodPile { X = x, Y = y, Amount = amount, Kind = kind, Seed = _rng.Next(100000) };
            Food.Add(f);
            return f;
        }

        void Log(string message) => Logged?.Invoke(message);

        public int CountAnts(int colony)
        {
            int n = 0;
            foreach (Ant a in Ants) if (a.Colony == colony) n++;
            return n;
        }

        public int CountAnts(int colony, Caste caste)
        {
            int n = 0;
            foreach (Ant a in Ants) if (a.Colony == colony && a.Caste == caste) n++;
            return n;
        }

        // ------------------------------------------------------------------ player commands

        /// <summary>Rally: nearby idle nestmates follow the Scout for a while.</summary>
        public int Rally()
        {
            if (Over || Scout == null) return 0;
            int k = 0;
            foreach (Ant b in Ants)
            {
                if (k >= Config.RallyMax) break;
                if (b.Colony == PlayerColony && !b.IsScout && !b.Carrying && SimMath.Dist(b, Scout) < Config.RallyRadius)
                {
                    b.FollowTime = Config.RallyDuration;
                    k++;
                }
            }
            Log(k > 0 ? $"{k} nestmates are following you." : "Nobody close enough to hear you. Get nearer the others.");
            return k;
        }

        /// <summary>March: every soldier heads for the red nest. Has a cooldown.</summary>
        public int March()
        {
            if (Over || MarchCooldown > 0) return 0;
            int k = 0;
            foreach (Ant b in Ants)
            {
                if (b.Colony == PlayerColony && b.Caste == Caste.Soldier)
                {
                    b.MarchTime = Config.MarchDuration;
                    k++;
                }
            }
            if (k == 0)
            {
                Log("You have no soldiers yet. Turn the colony dial toward soldiers.");
                return 0;
            }
            MarchCooldown = Config.MarchCooldown;
            Log($"{k} soldiers march on the red nest!");
            return k;
        }

        // ------------------------------------------------------------------ simulation

        public void Step(float dt)
        {
            if (Over) return;
            Clock += dt;

            // Iterate by index: hatching and deaths happen after the loop.
            for (int i = 0; i < Ants.Count; i++) UpdateAnt(Ants[i], dt);

            HandleDeaths();
            UpdateHatching(dt);
            UpdateRivalMarch(dt);
            if (MarchCooldown > 0) MarchCooldown -= dt;
            SpawnWildFood(dt);
            UpdateSpider(dt);

            _evapTimer += dt;
            if (_evapTimer > 0.1f)
            {
                Scent.Scale((float)Math.Pow(Config.ScentKeepPerSecond, _evapTimer));
                _evapTimer = 0f;
            }

            CheckEnd();
        }

        void UpdateAnt(Ant a, float dt)
        {
            Nest home = Nests[a.Colony];
            Nest enemyNest = Nests[1 - a.Colony];
            CasteStats st = Config.Stats(a.Caste);

            a.ThinkTimer -= dt;
            if (a.ThinkTimer <= 0)
            {
                a.ThinkTimer = _rng.Range(0.18f, 0.3f);
                float range = a.IsScout ? 14f : (a.FollowTime > 0 || a.MarchTime > 0) ? 90f : st.Sense;
                a.Enemy = NearestEnemy(a, range);
                a.TargetFood = a.Carrying ? null : NearestFood(a, 46f);
            }
            if (a.Enemy != null && a.Enemy.Dead) a.Enemy = null;
            if (a.TargetFood != null && a.TargetFood.Depleted) a.TargetFood = null;
            if (a.FollowTime > 0) a.FollowTime -= dt;
            if (a.MarchTime > 0) a.MarchTime -= dt;

            // Fighting: lock on when touching.
            Ant en = a.Enemy;
            float speedMul = 1f;
            bool hasWant = false;
            float want = 0f;
            float dps = a.IsScout ? Config.ScoutDps : st.Dps;

            if (en != null && SimMath.Dist(a, en) < 9f)
            {
                en.Hp -= dps * dt;
                a.Angle = SimMath.AngleTo(a, en);
                a.Phase += dt * 14f;
                a.Fighting = true;
                if (!a.IsScout) return;
            }
            else a.Fighting = false;

            if (Spider != null && SimMath.Dist(a, Spider) < 16f)
            {
                Spider.Hp -= dps * dt;
                a.Fighting = true;
            }

            if (a.Carrying)
            {
                a.CarryTime += dt;
                float strength = a.IsScout ? 1f : Math.Max(0.15f, 1f - a.CarryTime / 14f);
                Scent.Deposit(a.Colony, a.X, a.Y, strength * 5f * dt);
            }

            if (a.IsScout)
            {
                ControlScout(a, dt);
                return;
            }

            if (en != null && (a.Caste == Caste.Soldier || a.FollowTime > 0 || a.MarchTime > 0 || SimMath.Dist(a, en) < 16f))
            {
                want = SimMath.AngleTo(a, en); hasWant = true;
            }
            else if (Spider != null && a.Caste == Caste.Worker && a.FollowTime <= 0 && SimMath.Dist(a, Spider) < 60f)
            {
                want = SimMath.AngleTo(Spider, a); hasWant = true; // flee
            }
            else if (a.MarchTime > 0)
            {
                want = SimMath.AngleTo(a, enemyNest); hasWant = true;
                if (SimMath.Dist(a, enemyNest) < 28f)
                {
                    enemyNest.Hp -= st.Dps * 0.15f * dt;
                    hasWant = false;
                    speedMul = 0.3f;
                }
            }
            else if (a.FollowTime > 0 && Scout != null)
            {
                if (SimMath.Dist(a, Scout) > 28f) { want = SimMath.AngleTo(a, Scout) + _rng.Range(-0.3f, 0.3f); hasWant = true; }
                else speedMul = 0.4f;
            }
            else if (a.Carrying)
            {
                want = SimMath.AngleTo(a, home); hasWant = true;
                if (SimMath.Dist(a, home) < 12f)
                {
                    home.Food++;
                    a.Carrying = false;
                    a.Angle += SimMath.Pi;
                }
            }
            else if (a.Caste == Caste.Soldier)
            {
                if (SimMath.Dist(a, home) > 170f) { want = SimMath.AngleTo(a, home); hasWant = true; }
                speedMul = 0.75f;
            }
            else if (a.TargetFood != null)
            {
                FoodPile f = a.TargetFood;
                want = SimMath.AngleTo(a, f); hasWant = true;
                if (SimMath.Dist(a, f) < f.Radius + 3f)
                {
                    Take(a, f);
                    a.TargetFood = null;
                    a.Angle += SimMath.Pi;
                }
            }
            else
            {
                // Follow the strongest scent ahead: sample left, centre and right.
                float best = 0.04f;
                bool found = false;
                float bestOffset = 0f;
                for (int k = -1; k <= 1; k++)
                {
                    float o = k * 0.6f;
                    float v = Scent.Sample(a.Colony, a.X + (float)Math.Cos(a.Angle + o) * 16f, a.Y + (float)Math.Sin(a.Angle + o) * 16f);
                    if (v > best) { best = v; bestOffset = o; found = true; }
                }
                if (found) { want = a.Angle + bestOffset; hasWant = true; }
            }

            if (hasWant)
            {
                float d = SimMath.WrapAngle(want - a.Angle);
                a.Angle += SimMath.Clamp(d, -5f * dt, 5f * dt);
            }
            a.Angle += _rng.Range(-1f, 1f) * (hasWant ? 1.2f : 3f) * dt;
            Move(a, st.Speed * speedMul, dt);
        }

        void ControlScout(Ant a, float dt)
        {
            float dx = MoveX, dy = MoveY;
            if (dx == 0 && dy == 0 && HasPointer)
            {
                dx = PointerX - a.X;
                dy = PointerY - a.Y;
                if (Math.Sqrt(dx * dx + dy * dy) < 5) dx = dy = 0;
            }
            if (dx != 0 || dy != 0)
            {
                a.Angle = (float)Math.Atan2(dy, dx);
                Move(a, Config.ScoutSpeed, dt);
            }

            if (!a.Carrying)
            {
                FoodPile f = NearestFood(a, 4f);
                if (f != null)
                {
                    Take(a, f);
                    Log("Got it! Carry it home and your trail will lead others back.");
                }
            }
            else if (SimMath.Dist(a, Nests[PlayerColony]) < 16f)
            {
                Nests[PlayerColony].Food++;
                a.Carrying = false;
            }
        }

        void Move(Ant a, float speed, float dt)
        {
            a.X += (float)Math.Cos(a.Angle) * speed * dt;
            a.Y += (float)Math.Sin(a.Angle) * speed * dt;
            a.Phase += speed * dt * 0.45f;
            float w = Config.Width, h = Config.Height;
            if (a.X < 4 || a.X > w - 4) { a.X = SimMath.Clamp(a.X, 4, w - 4); a.Angle = SimMath.Pi - a.Angle; }
            if (a.Y < 4 || a.Y > h - 4) { a.Y = SimMath.Clamp(a.Y, 4, h - 4); a.Angle = -a.Angle; }
        }

        void Take(Ant a, FoodPile f)
        {
            if (f.Depleted) return;
            f.Amount--;
            a.Carrying = true;
            a.CarryTime = 0f;
            if (f.Depleted) Food.Remove(f);
        }

        Ant NearestEnemy(Ant a, float range)
        {
            Ant best = null;
            float bestDist = range;
            foreach (Ant b in Ants)
            {
                if (b.Colony == a.Colony || b.Dead) continue;
                // Cheap Manhattan pre-check before the square root.
                if (Math.Abs(b.X - a.X) + Math.Abs(b.Y - a.Y) >= bestDist * 1.4f) continue;
                float d = SimMath.Dist(a, b);
                if (d < bestDist) { bestDist = d; best = b; }
            }
            return best;
        }

        FoodPile NearestFood(Ant a, float range)
        {
            FoodPile best = null;
            float bestDist = range;
            foreach (FoodPile f in Food)
            {
                float d = SimMath.Dist(a, f) - f.Radius;
                if (d < bestDist) { bestDist = d; best = f; }
            }
            return best;
        }

        void HandleDeaths()
        {
            foreach (Ant a in Ants)
            {
                if (a.Hp <= 0 && !a.Dead)
                {
                    a.Dead = true;
                    AddFood(a.X, a.Y, a.Caste == Caste.Soldier ? 4 : 2, FoodKind.Body);
                }
            }

            if (Scout != null && Scout.Dead)
            {
                // Body swap: wake up in the nearest nestmate, preferring workers.
                Ant old = Scout;
                Scout = null;
                float best = float.MaxValue;
                foreach (Ant b in Ants)
                {
                    if (b.Colony != PlayerColony || b.Dead) continue;
                    float d = SimMath.Dist(b, old) + (b.Caste == Caste.Soldier ? 60f : 0f);
                    if (d < best) { best = d; Scout = b; }
                }
                if (Scout != null)
                {
                    Scout.IsScout = true;
                    Scout.FollowTime = 0;
                    Scout.MarchTime = 0;
                    Log("Your ant fell. You wake up in another body.");
                }
            }

            Ants.RemoveAll(a => a.Dead);
        }

        void UpdateHatching(float dt)
        {
            for (int c = 0; c < 2; c++)
            {
                Nest n = Nests[c];
                _hatchTimer[c] -= dt;
                if (_hatchTimer[c] <= 0 && n.Food >= Config.HatchCost && CountAnts(c) < Config.ColonyCap)
                {
                    _hatchTimer[c] = c == PlayerColony ? Config.PlayerHatchInterval : Config.RivalHatchInterval;
                    n.Food -= Config.HatchCost;
                    float share = c == PlayerColony ? SoldierShare : (RivalThreatened() ? 0.55f : 0.3f);
                    Spawn(c, _rng.Value < share ? Caste.Soldier : Caste.Worker);
                }
                if (n.Hp < Config.NestMaxHp) n.Hp = Math.Min(Config.NestMaxHp, n.Hp + dt * Config.NestRegen);
            }
        }

        bool RivalThreatened()
        {
            Nest rn = Nests[RivalColony];
            foreach (Ant a in Ants)
                if (a.Colony == PlayerColony && SimMath.Dist(a, rn) < 160f) return true;
            return false;
        }

        void UpdateRivalMarch(float dt)
        {
            _rivalMarchTimer -= dt;
            if (_rivalMarchTimer > 0) return;
            _rivalMarchTimer = _rng.Range(70f, 95f);
            int soldiers = CountAnts(RivalColony, Caste.Soldier);
            if (soldiers < 6) return;
            foreach (Ant a in Ants)
                if (a.Colony == RivalColony && a.Caste == Caste.Soldier) a.MarchTime = 40f;
            Log("Red soldiers are marching on your nest! Breed soldiers or rally a defence.");
        }

        void SpawnWildFood(float dt)
        {
            if (_rng.Value >= dt / 9f) return;
            int wild = 0;
            foreach (FoodPile f in Food) if (f.Kind != FoodKind.Body) wild++;
            if (wild >= Config.MaxWildFood) return;

            float x = 0, y = 0;
            for (int t = 0; t < 20; t++)
            {
                x = _rng.Range(60, Config.Width - 60);
                y = _rng.Range(60, Config.Height - 60);
                if (SimMath.Dist(Nests[0].X, Nests[0].Y, x, y) > 150 && SimMath.Dist(Nests[1].X, Nests[1].Y, x, y) > 150) break;
            }
            var kinds = new[] { FoodKind.Crumb, FoodKind.Seed, FoodKind.Sugar };
            AddFood(x, y, (int)_rng.Range(18, 40), kinds[_rng.Next(3)]);
        }

        void UpdateSpider(float dt)
        {
            if (Spider == null)
            {
                _spiderTimer -= dt;
                if (_spiderTimer <= 0)
                {
                    Spider = new Spider
                    {
                        X = _rng.Range(300, 900),
                        Y = _rng.Value < 0.5f ? -20 : Config.Height + 20,
                        Hp = Config.SpiderHp,
                        MaxHp = Config.SpiderHp,
                    };
                    Log("A spider has crept into the yard. Workers will scatter.");
                }
                return;
            }

            Spider s = Spider;
            s.ThinkTimer -= dt;
            s.Cooldown -= dt;
            if (s.ThinkTimer <= 0)
            {
                s.ThinkTimer = 0.3f;
                float best = 130f;
                s.Target = null;
                foreach (Ant a in Ants)
                {
                    float d = SimMath.Dist(a, s);
                    if (d < best) { best = d; s.Target = a; }
                }
            }
            if (s.Target != null && s.Target.Dead) s.Target = null;

            float want = s.Target != null ? SimMath.AngleTo(s, s.Target) : s.Angle + _rng.Range(-1, 1);
            s.Angle += SimMath.Clamp(SimMath.WrapAngle(want - s.Angle), -3f * dt, 3f * dt);
            float speed = s.Target != null ? 44f : 26f;
            s.X += (float)Math.Cos(s.Angle) * speed * dt;
            s.Y += (float)Math.Sin(s.Angle) * speed * dt;
            s.Phase += speed * dt * 0.3f;
            s.X = SimMath.Clamp(s.X, -30, Config.Width + 30);
            s.Y = SimMath.Clamp(s.Y, -30, Config.Height + 30);
            if (s.X < 20 || s.X > Config.Width - 20 || s.Y < 20 || s.Y > Config.Height - 20)
                s.Angle += SimMath.WrapAngle(SimMath.AngleTo(s.X, s.Y, Config.Width / 2, Config.Height / 2) - s.Angle) * dt * 2f;

            if (s.Target != null && s.Cooldown <= 0 && SimMath.Dist(s, s.Target) < 17f)
            {
                s.Target.Hp -= Config.SpiderBite;
                s.Cooldown = 1.3f;
            }

            if (s.Hp <= 0)
            {
                AddFood(s.X, s.Y, 45, FoodKind.Carcass);
                Spider = null;
                _spiderTimer = _rng.Range(80, 110);
                Log("The spider is down! A feast lies on the lawn.");
            }
        }

        void CheckEnd()
        {
            if (Over) return;
            bool rivalGone = Nests[RivalColony].Hp <= 0 || (CountAnts(RivalColony) == 0 && Nests[RivalColony].Food < Config.HatchCost);
            bool playerGone = Nests[PlayerColony].Hp <= 0 || (CountAnts(PlayerColony) == 0 && Nests[PlayerColony].Food < Config.HatchCost) || Scout == null;
            if (rivalGone) Finish(true);
            else if (playerGone) Finish(false);
        }

        void Finish(bool won)
        {
            Over = true;
            PlayerWon = won;
            Ended?.Invoke(won);
        }
    }
}
