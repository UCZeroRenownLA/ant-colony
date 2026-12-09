using System.Collections.Generic;
using AntColony.Simulation;
using UnityEngine;

namespace AntColony.View
{
    /// <summary>
    /// Draws a <see cref="World"/> with pooled SpriteRenderers. Works in both the Built-in and URP 2D pipelines
    /// because it only uses SpriteRenderers with their default material.
    /// </summary>
    public sealed class WorldView : MonoBehaviour
    {
        /// <summary>World units per yard unit. 1/8 makes the 1200x752 yard 150x94 units.</summary>
        public const float WorldPerYard = 1f / 8f;

        const int OrderLawn = 0, OrderScent = 1, OrderFood = 2, OrderRing = 3, OrderAnt = 4, OrderSpider = 5, OrderBars = 6;

        World _world;
        SpriteRenderer _lawn, _scent, _spider, _spiderBarBack, _spiderBarFill;
        Texture2D _scentTex;
        Color32[] _scentPixels;
        Transform _ring;

        Sprite _disc, _ringSprite, _pixel, _spiderSprite;
        readonly Sprite[,] _antSprites = new Sprite[2, 2];
        readonly Dictionary<int, Sprite> _foodSprites = new Dictionary<int, Sprite>();

        readonly List<AntVisual> _ants = new List<AntVisual>();
        readonly List<SpriteRenderer> _food = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> _followMarks = new List<SpriteRenderer>();
        readonly List<Bar> _bars = new List<Bar>();
        int _barsUsed, _marksUsed;

        public bool ShowScent { get; set; } = true;

        sealed class AntVisual
        {
            public SpriteRenderer Body;
            public SpriteRenderer Crumb;
        }

        sealed class Bar
        {
            public SpriteRenderer Back, Fill;
        }

        /// <summary>Yard (y down) to Unity world (y up), with the yard's top-left at (0, height).</summary>
        public Vector3 ToWorld(float x, float y) => new Vector3(x * WorldPerYard, (_world.Config.Height - y) * WorldPerYard, 0f);

        public Vector2 ToYard(Vector3 world) => new Vector2(world.x / WorldPerYard, _world.Config.Height - world.y / WorldPerYard);

        public Vector2 YardSize => new Vector2(_world.Config.Width * WorldPerYard, _world.Config.Height * WorldPerYard);

        public void Bind(World world, int artSeed)
        {
            _world = world;
            if (_disc == null) CreateSharedArt();

            if (_lawn == null) _lawn = NewRenderer("Lawn", OrderLawn);
            if (_lawn.sprite != null) Destroy(_lawn.sprite.texture);
            _lawn.sprite = ProceduralArt.Lawn(world.Config, world.Nests, artSeed, WorldPerYard);
            _lawn.transform.position = ToWorld(world.Config.Width / 2, world.Config.Height / 2);

            if (_scent == null)
            {
                _scent = NewRenderer("Scent", OrderScent);
                int cols = world.Scent.Columns, rows = world.Scent.Rows;
                _scentTex = new Texture2D(cols, rows, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                _scentPixels = new Color32[cols * rows];
                _scent.sprite = Sprite.Create(_scentTex, new Rect(0, 0, cols, rows), new Vector2(0.5f, 0.5f), 1f / (world.Scent.CellSize * WorldPerYard));
            }
            _scent.transform.position = ToWorld(world.Config.Width / 2, world.Config.Height / 2);

            if (_ring == null)
            {
                var r = NewRenderer("ScoutRing", OrderRing);
                r.sprite = _ringSprite;
                r.color = ProceduralArt.Gold;
                _ring = r.transform;
            }

            if (_spider == null)
            {
                _spider = NewRenderer("Spider", OrderSpider);
                _spider.sprite = _spiderSprite;
            }
        }

        void CreateSharedArt()
        {
            _disc = ProceduralArt.Disc();
            _ringSprite = ProceduralArt.Ring();
            _pixel = ProceduralArt.Pixel();
            _spiderSprite = ProceduralArt.Spider(WorldPerYard);
            _antSprites[0, 0] = ProceduralArt.Ant(ProceduralArt.BlackBody, ProceduralArt.BlackHighlight, false, WorldPerYard);
            _antSprites[0, 1] = ProceduralArt.Ant(ProceduralArt.BlackBody, ProceduralArt.BlackHighlight, true, WorldPerYard);
            _antSprites[1, 0] = ProceduralArt.Ant(ProceduralArt.RedBody, ProceduralArt.RedHighlight, false, WorldPerYard);
            _antSprites[1, 1] = ProceduralArt.Ant(ProceduralArt.RedBody, ProceduralArt.RedHighlight, true, WorldPerYard);
        }

        SpriteRenderer NewRenderer(string name, int order, Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sortingOrder = order;
            return r;
        }

        public void Render(float time)
        {
            if (_world == null) return;
            _barsUsed = 0;
            _marksUsed = 0;

            RenderScent();
            RenderFood();
            RenderAnts();
            RenderSpider();
            RenderNests();

            for (int i = _barsUsed; i < _bars.Count; i++) { _bars[i].Back.enabled = false; _bars[i].Fill.enabled = false; }
            for (int i = _marksUsed; i < _followMarks.Count; i++) _followMarks[i].enabled = false;

            Ant scout = _world.Scout;
            _ring.gameObject.SetActive(scout != null);
            if (scout != null)
            {
                float pulse = 1f + Mathf.Sin(time * 5f) * 0.15f;
                _ring.position = ToWorld(scout.X, scout.Y);
                _ring.localScale = Vector3.one * (26f * pulse * WorldPerYard);
            }
        }

        void RenderScent()
        {
            _scent.enabled = ShowScent;
            if (!ShowScent) return;
            PheromoneField f = _world.Scent;
            float[] g0 = f.Layer(0), g1 = f.Layer(1);
            int cols = f.Columns, rows = f.Rows;
            for (int row = 0; row < rows; row++)
            {
                // Yard row 0 is the top; texture row 0 is the bottom.
                int src = row * cols, dst = (rows - 1 - row) * cols;
                for (int c = 0; c < cols; c++)
                {
                    float a = Mathf.Min(1f, g0[src + c] / 2f), b = Mathf.Min(1f, g1[src + c] / 2f);
                    float sum = a + b + 1e-6f;
                    _scentPixels[dst + c] = new Color32(
                        255,
                        (byte)((210f * a + 90f * b) / sum),
                        (byte)((90f * a + 110f * b) / sum),
                        (byte)Mathf.Min(150f, (a + b) * 150f));
                }
            }
            _scentTex.SetPixels32(_scentPixels);
            _scentTex.Apply(false);
        }

        void RenderFood()
        {
            List<FoodPile> piles = _world.Food;
            while (_food.Count < piles.Count) _food.Add(NewRenderer("Food", OrderFood));
            for (int i = 0; i < _food.Count; i++)
            {
                SpriteRenderer r = _food[i];
                if (i >= piles.Count) { r.enabled = false; continue; }
                FoodPile f = piles[i];
                r.enabled = true;
                r.sprite = FoodSprite(f);
                r.transform.position = ToWorld(f.X, f.Y);
                r.transform.localScale = Vector3.one * (f.Radius * 2f * WorldPerYard);
            }
        }

        Sprite FoodSprite(FoodPile f)
        {
            int key = (int)f.Kind * 8 + (f.Seed & 7); // eight variations per kind is plenty
            if (!_foodSprites.TryGetValue(key, out Sprite s))
            {
                s = ProceduralArt.FoodPile(f.Kind, key);
                _foodSprites[key] = s;
            }
            return s;
        }

        void RenderAnts()
        {
            List<Ant> ants = _world.Ants;
            while (_ants.Count < ants.Count)
            {
                var body = NewRenderer("Ant", OrderAnt);
                var crumb = NewRenderer("Crumb", OrderAnt + 1, body.transform);
                crumb.sprite = _disc;
                crumb.color = new Color32(242, 223, 166, 255);
                crumb.transform.localPosition = new Vector3(6.2f * 1.5f * WorldPerYard, 0, 0);
                crumb.transform.localScale = Vector3.one * (3.4f * WorldPerYard);
                _ants.Add(new AntVisual { Body = body, Crumb = crumb });
            }

            for (int i = 0; i < _ants.Count; i++)
            {
                AntVisual v = _ants[i];
                if (i >= ants.Count) { v.Body.gameObject.SetActive(false); continue; }
                Ant a = ants[i];
                v.Body.gameObject.SetActive(true);
                v.Body.sprite = _antSprites[a.Colony, a.Caste == Caste.Soldier ? 1 : 0];
                float wobble = Mathf.Sin(a.Phase) * 6f;
                v.Body.transform.position = ToWorld(a.X, a.Y);
                v.Body.transform.rotation = Quaternion.Euler(0, 0, -a.Angle * Mathf.Rad2Deg + wobble);
                v.Body.transform.localScale = Vector3.one * (a.Caste == Caste.Soldier ? 1.35f : 1f);
                v.Crumb.enabled = a.Carrying;

                if (a.Hp < a.MaxHp)
                    DrawBar(a.X, a.Y - 10, 12, 2, a.Hp / a.MaxHp, a.Colony == 1 ? new Color32(255, 138, 106, 255) : new Color32(255, 216, 106, 255));
                if (a.FollowTime > 0) DrawFollowMark(a.X, a.Y - 9);
            }
        }

        void RenderSpider()
        {
            Spider s = _world.Spider;
            _spider.enabled = s != null;
            if (s == null) return;
            float wobble = Mathf.Sin(s.Phase) * 4f;
            _spider.transform.position = ToWorld(s.X, s.Y);
            _spider.transform.rotation = Quaternion.Euler(0, 0, -s.Angle * Mathf.Rad2Deg + wobble);
            DrawBar(s.X, s.Y - 26, 32, 3, Mathf.Max(0, s.Hp) / s.MaxHp, new Color32(232, 214, 176, 255));
        }

        void RenderNests()
        {
            foreach (Nest n in _world.Nests)
                if (n.Hp < _world.Config.NestMaxHp)
                    DrawBar(n.X, n.Y + 18, 48, 4, Mathf.Max(0, n.Hp) / _world.Config.NestMaxHp,
                        n.Colony == 1 ? new Color32(255, 122, 90, 255) : (Color32)ProceduralArt.Gold);
        }

        void DrawBar(float x, float y, float width, float height, float fill, Color32 color)
        {
            if (_barsUsed == _bars.Count)
            {
                var back = NewRenderer("BarBack", OrderBars);
                var front = NewRenderer("BarFill", OrderBars + 1);
                back.sprite = _pixel;
                front.sprite = _pixel;
                back.color = new Color(0, 0, 0, 0.55f);
                _bars.Add(new Bar { Back = back, Fill = front });
            }
            Bar b = _bars[_barsUsed++];
            b.Back.enabled = b.Fill.enabled = true;
            fill = Mathf.Clamp01(fill);
            Vector3 left = ToWorld(x - width / 2, y);
            b.Back.transform.position = left + new Vector3(width * WorldPerYard / 2, 0, 0);
            b.Back.transform.localScale = new Vector3(width * WorldPerYard, height * WorldPerYard, 1);
            b.Fill.transform.position = left + new Vector3(width * fill * WorldPerYard / 2, 0, 0);
            b.Fill.transform.localScale = new Vector3(width * fill * WorldPerYard, height * WorldPerYard, 1);
            b.Fill.color = color;
        }

        void DrawFollowMark(float x, float y)
        {
            if (_marksUsed == _followMarks.Count)
            {
                var m = NewRenderer("FollowMark", OrderBars);
                m.sprite = _disc;
                m.color = ProceduralArt.Gold;
                m.transform.localScale = Vector3.one * (3.2f * WorldPerYard);
                _followMarks.Add(m);
            }
            SpriteRenderer r = _followMarks[_marksUsed++];
            r.enabled = true;
            r.transform.position = ToWorld(x, y);
        }
    }
}
