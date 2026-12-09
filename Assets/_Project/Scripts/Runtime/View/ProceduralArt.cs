using System;
using AntColony.Simulation;
using UnityEngine;

namespace AntColony.View
{
    /// <summary>
    /// Placeholder art drawn into textures at startup, so the project runs with no imported assets.
    /// Replace each sprite with hand-drawn art later; the view code only needs the Sprite.
    /// </summary>
    public static class ProceduralArt
    {
        public static readonly Color32 BlackBody = new Color32(22, 17, 13, 255);
        public static readonly Color32 BlackHighlight = new Color32(90, 74, 60, 255);
        public static readonly Color32 RedBody = new Color32(178, 48, 29, 255);
        public static readonly Color32 RedHighlight = new Color32(239, 122, 82, 255);
        public static readonly Color Gold = new Color32(255, 200, 61, 255);

        /// <summary>Canvas for drawing simple shapes into a texture.</summary>
        sealed class Painter
        {
            public readonly int W, H;
            public readonly Color32[] Px;

            public Painter(int w, int h, Color32 fill)
            {
                W = w; H = h;
                Px = new Color32[w * h];
                for (int i = 0; i < Px.Length; i++) Px[i] = fill;
            }

            public void Blend(int x, int y, Color32 c)
            {
                if (x < 0 || y < 0 || x >= W || y >= H) return;
                int i = y * W + x;
                if (c.a == 255) { Px[i] = c; return; }
                Color32 d = Px[i];
                float a = c.a / 255f;
                Px[i] = new Color32(
                    (byte)(d.r + (c.r - d.r) * a),
                    (byte)(d.g + (c.g - d.g) * a),
                    (byte)(d.b + (c.b - d.b) * a),
                    (byte)Math.Max(d.a, c.a));
            }

            public void Ellipse(float cx, float cy, float rx, float ry, Color32 c, float rotation = 0f)
            {
                float r = Math.Max(rx, ry);
                float cos = Mathf.Cos(rotation), sin = Mathf.Sin(rotation);
                for (int y = (int)(cy - r - 1); y <= (int)(cy + r + 1); y++)
                    for (int x = (int)(cx - r - 1); x <= (int)(cx + r + 1); x++)
                    {
                        float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                        float u = dx * cos + dy * sin, v = -dx * sin + dy * cos;
                        if (u * u / (rx * rx) + v * v / (ry * ry) <= 1f) Blend(x, y, c);
                    }
            }

            public void Line(float x0, float y0, float x1, float y1, float width, Color32 c)
            {
                float len = Mathf.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));
                int steps = Math.Max(1, (int)(len * 2));
                for (int i = 0; i <= steps; i++)
                {
                    float t = i / (float)steps;
                    Ellipse(x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, width * 0.5f, width * 0.5f, c);
                }
            }

            public Sprite ToSprite(float pixelsPerUnit, FilterMode filter = FilterMode.Bilinear)
            {
                var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = filter, wrapMode = TextureWrapMode.Clamp };
                tex.SetPixels32(Px);
                tex.Apply(false, true);
                return Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), pixelsPerUnit);
            }
        }

        static readonly Color32 Clear = new Color32(0, 0, 0, 0);

        /// <summary>
        /// An ant facing +x. Texture is 48x32 at 2 texels per yard unit, so it covers 24x16 yard units.
        /// </summary>
        public static Sprite Ant(Color32 body, Color32 highlight, bool soldier, float worldPerYard)
        {
            const float k = 2f * 1.5f; // texels per prototype unit (prototype drew ants at 1.5x)
            var p = new Painter(48, 32, Clear);
            float cx = 24, cy = 16;
            // legs
            for (int i = -1; i <= 1; i++)
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    float sw = i * 0.6f;
                    p.Line(cx + i * 1.4f * k, cy, cx + (i * 1.8f + sw) * k, cy + sd * 3f * k, 1.4f, body);
                    p.Line(cx + (i * 1.8f + sw) * k, cy + sd * 3f * k, cx + (i * 2.6f + sw * 1.3f) * k, cy + sd * 5f * k, 1.4f, body);
                }
            // abdomen, waist, head
            p.Ellipse(cx - 4.2f * k, cy, 3.4f * k, 2.5f * k, body);
            p.Ellipse(cx, cy, 1.9f * k, 1.3f * k, body);
            float hr = soldier ? 2.3f : 1.8f, hry = soldier ? 2.0f : 1.6f;
            p.Ellipse(cx + 3.3f * k, cy, hr * k, hry * k, body);
            // mandibles or antennae
            if (soldier)
            {
                p.Line(cx + 4.5f * k, cy - 1.4f * k, cx + 6.6f * k, cy - 0.4f * k, 1.6f, body);
                p.Line(cx + 4.5f * k, cy + 1.4f * k, cx + 6.6f * k, cy + 0.4f * k, 1.6f, body);
            }
            else
            {
                p.Line(cx + 4.4f * k, cy - 0.8f * k, cx + 6.5f * k, cy - 2.4f * k, 1.2f, body);
                p.Line(cx + 4.4f * k, cy + 0.8f * k, cx + 6.5f * k, cy + 2.4f * k, 1.2f, body);
            }
            p.Ellipse(cx - 4.8f * k, cy + 0.8f * k, 1.2f * k, 0.7f * k, highlight);
            return p.ToSprite(2f / worldPerYard);
        }

        /// <summary>A soft disc used for crumbs, the Scout ring fill and generic markers. Covers 1 world unit.</summary>
        public static Sprite Disc()
        {
            var p = new Painter(32, 32, Clear);
            p.Ellipse(16, 16, 15.5f, 15.5f, new Color32(255, 255, 255, 255));
            return p.ToSprite(32);
        }

        /// <summary>A thin ring. Covers 1 world unit.</summary>
        public static Sprite Ring()
        {
            var p = new Painter(64, 64, Clear);
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - 32) * (x + 0.5f - 32) + (y + 0.5f - 32) * (y + 0.5f - 32));
                    if (d < 31 && d > 27) p.Blend(x, y, new Color32(255, 255, 255, 255));
                    else if (d <= 27) p.Blend(x, y, new Color32(255, 255, 255, 50));
                }
            return p.ToSprite(64);
        }

        /// <summary>A 1x1 white pixel for bars. Covers 1 world unit.</summary>
        public static Sprite Pixel()
        {
            var p = new Painter(1, 1, new Color32(255, 255, 255, 255));
            return p.ToSprite(1, FilterMode.Point);
        }

        /// <summary>A food pile: a cluster of small pieces. Covers 1 world unit; scale by pile radius.</summary>
        public static Sprite FoodPile(FoodKind kind, int seed)
        {
            Color32 a, b;
            switch (kind)
            {
                case FoodKind.Seed: a = new Color32(91, 58, 30, 255); b = new Color32(138, 95, 52, 255); break;
                case FoodKind.Sugar: a = new Color32(246, 242, 234, 255); b = new Color32(255, 255, 255, 255); break;
                case FoodKind.Body: a = new Color32(58, 42, 32, 255); b = new Color32(106, 74, 58, 255); break;
                case FoodKind.Carcass: a = new Color32(74, 52, 36, 255); b = new Color32(122, 90, 64, 255); break;
                default: a = new Color32(217, 176, 106, 255); b = new Color32(240, 211, 154, 255); break;
            }
            var rng = new System.Random(seed);
            var p = new Painter(48, 48, Clear);
            for (int i = 0; i < 14; i++)
            {
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f, d = (float)rng.NextDouble() * 16f;
                float x = 24 + Mathf.Cos(ang) * d, y = 24 + Mathf.Sin(ang) * d;
                p.Ellipse(x + 1, y - 1.5f, 4.5f, 3.8f, new Color32(0, 0, 0, 50), ang);
                p.Ellipse(x, y, 4.5f, 3.8f, i % 3 == 0 ? b : a, ang);
            }
            return p.ToSprite(48);
        }

        /// <summary>The spider, facing +x. Covers 56x56 yard units.</summary>
        public static Sprite Spider(float worldPerYard)
        {
            var p = new Painter(112, 112, Clear);
            float cx = 64, cy = 56, k = 2f;
            var leg = new Color32(42, 28, 20, 255);
            for (int i = 0; i < 4; i++)
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    float bx = 4 - i * 3;
                    float mx = bx + (i < 2 ? 8 : -4), ex = bx + (i < 2 ? 14 : -12);
                    p.Line(cx + bx * k, cy, cx + mx * k, cy + sd * 14 * k, 3.5f, leg);
                    p.Line(cx + mx * k, cy + sd * 14 * k, cx + ex * k, cy + sd * 22 * k, 3f, leg);
                }
            p.Ellipse(cx - 11 * k, cy, 12 * k, 9 * k, new Color32(46, 32, 24, 255));
            p.Ellipse(cx + 4 * k, cy, 7 * k, 6 * k, new Color32(61, 43, 32, 255));
            var spot = new Color32(201, 164, 106, 255);
            foreach (var s in new[] { new Vector2(-7, -3), new Vector2(-7, 3), new Vector2(-13, 0), new Vector2(-17, -3), new Vector2(-17, 3) })
                p.Ellipse(cx + s.x * k, cy + s.y * k, 1.3f * k, 1.3f * k, spot);
            p.Ellipse(cx + 9 * k, cy - 2 * k, 1.2f * k, 1.2f * k, new Color32(255, 90, 58, 255));
            p.Ellipse(cx + 9 * k, cy + 2 * k, 1.2f * k, 1.2f * k, new Color32(255, 90, 58, 255));
            return p.ToSprite(2f / worldPerYard);
        }

        /// <summary>
        /// The lawn, drawn once per match: grass, bare dirt, pebbles, clover and the two nest mounds.
        /// Texture is half the yard's resolution. Yard y grows downward, texture y grows upward.
        /// </summary>
        public static Sprite Lawn(SimConfig cfg, Nest[] nests, int seed, float worldPerYard)
        {
            const float res = 0.5f; // texels per yard unit
            int w = (int)(cfg.Width * res), h = (int)(cfg.Height * res);
            var rng = new System.Random(seed);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var p = new Painter(w, h, Clear);
            Color top = new Color32(93, 130, 51, 255), bottom = new Color32(75, 108, 39, 255);

            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float t = (x / (float)w + (1f - y / (float)h)) * 0.5f;
                    Color c = Color.Lerp(top, bottom, t);
                    float n = R(-0.035f, 0.035f);
                    p.Px[y * w + x] = new Color(c.r + n, c.g + n, c.b + n * 0.5f, 1f);
                }

            // bare dirt patches (yard coordinates)
            float[,] dirt = { { 600, 380, 230 }, { 180, 610, 140 }, { 1030, 140, 140 }, { 880, 600, 110 }, { 330, 170, 95 } };
            for (int i = 0; i < dirt.GetLength(0); i++)
                SoftBlob(p, dirt[i, 0] * res, h - dirt[i, 1] * res, dirt[i, 2] * res * 1.25f, dirt[i, 2] * res, new Color(0.54f, 0.42f, 0.27f), 0.75f);

            // grass blades
            for (int i = 0; i < 4000; i++)
            {
                float x = R(0, w), y = R(0, h), l = R(1.5f, 4.5f), a = R(1f, 2.2f);
                Color32 g = Color.HSVToRGB(R(78, 100) / 360f, R(0.35f, 0.55f), R(0.22f, 0.42f));
                g.a = 200;
                p.Line(x, y, x + Mathf.Cos(a) * l, y + Mathf.Sin(a) * l, 0.6f, g);
            }

            // clover
            for (int i = 0; i < 40; i++)
            {
                float x = R(0, w), y = R(0, h);
                Color32 g = Color.HSVToRGB(R(95, 115) / 360f, 0.45f, R(0.28f, 0.36f));
                for (int k = 0; k < 3; k++)
                {
                    float a = k * Mathf.PI * 2f / 3f + R(0, 1);
                    p.Ellipse(x + Mathf.Cos(a) * 2.5f, y + Mathf.Sin(a) * 2.5f, 2.5f, 2.5f, g);
                }
            }

            // pebbles (decoration only until Phase 1 makes terrain block movement)
            for (int i = 0; i < 70; i++)
            {
                float x = R(0, w), y = R(0, h), r = R(1.5f, 6f), a = R(0, 3);
                p.Ellipse(x + 1, y - 1.5f, r * 1.2f, r, new Color32(0, 0, 0, 42), a);
                p.Ellipse(x, y, r * 1.2f, r, Color.HSVToRGB(R(25, 45) / 360f, R(0.05f, 0.15f), R(0.48f, 0.66f)), a);
                p.Ellipse(x - r * 0.3f, y + r * 0.35f, r * 0.5f, r * 0.3f, new Color32(255, 255, 255, 48), a);
            }

            // nest mounds
            foreach (Nest n in nests)
            {
                float nx = n.X * res, ny = h - n.Y * res;
                SoftBlob(p, nx, ny, 24, 24, new Color(0.6f, 0.46f, 0.3f), 1f);
                for (int i = 0; i < 140; i++)
                {
                    float a = R(0, Mathf.PI * 2), r = R(5, 20);
                    p.Blend((int)(nx + Mathf.Cos(a) * r), (int)(ny + Mathf.Sin(a) * r), new Color(R(0.47f, 0.67f), R(0.35f, 0.47f), R(0.22f, 0.29f), 0.8f));
                }
                p.Ellipse(nx, ny, 4.5f, 3.5f, new Color32(29, 18, 10, 255));
            }

            return p.ToSprite(res / worldPerYard);
        }

        static void SoftBlob(Painter p, float cx, float cy, float rx, float ry, Color c, float strength)
        {
            for (int y = (int)(cy - ry); y <= (int)(cy + ry); y++)
                for (int x = (int)(cx - rx); x <= (int)(cx + rx); x++)
                {
                    float dx = (x - cx) / rx, dy = (y - cy) / ry;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d >= 1f) continue;
                    float a = Mathf.Clamp01((1f - d) / 0.35f) * strength;
                    Color32 col = c;
                    col.a = (byte)(a * 255);
                    p.Blend(x, y, col);
                }
        }
    }
}
