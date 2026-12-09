using System;
using System.Collections.Generic;
using UnityEngine;

namespace GridPuzzle
{
    /// <summary>
    /// Procedural placeholder sprites (white, tinted by Image.color), drawn from signed distance functions
    /// so edges are anti-aliased. Coordinates: pixels from the texture centre, y up.
    /// </summary>
    public static class SpriteFactory
    {
        const int S = 128;
        const float H = S / 2f;
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        public static Sprite RoundedSquare => Get("rsq", p => Box(p, H - 2, H - 2, 26));
        /// <summary>Rounded square with 9-slice borders, for panels and buttons of any size.</summary>
        public static Sprite Panel => Get("panel", p => Box(p, H - 2, H - 2, 34), new Vector4(40, 40, 40, 40));
        public static Sprite Circle => Get("circle", p => p.magnitude - (H - 3));
        public static Sprite Ring => Get("ring", p => Mathf.Abs(p.magnitude - 40) - 9);
        public static Sprite Cross => Get("x", p => Mathf.Min(Seg(p, new Vector2(-34, -34), new Vector2(34, 34)), Seg(p, new Vector2(-34, 34), new Vector2(34, -34))) - 9);
        /// <summary>Vertical bar edge to edge = Straight pipe at orientation 0 (Up/Down).</summary>
        public static Sprite PipeStraight => Get("pipeS", p => Seg(p, new Vector2(0, -80), new Vector2(0, 80)) - 13);
        /// <summary>Up + Right corner = Corner pipe at orientation 0.</summary>
        public static Sprite PipeCorner => Get("pipeC", p => Mathf.Min(Seg(p, new Vector2(0, 80), Vector2.zero), Seg(p, Vector2.zero, new Vector2(80, 0))) - 13);
        public static Sprite Diamond => Get("diamond", p => { float m = (Mathf.Abs(p.x) + Mathf.Abs(p.y)) * 0.7071f; return Mathf.Min(Mathf.Abs(m - 36) - 6, m - 17); });
        /// <summary>Coin: a ring around a filled centre.</summary>
        public static Sprite Coin => Get("coin", p => Mathf.Min(Mathf.Abs(p.magnitude - 50) - 8, p.magnitude - 32));
        public static Sprite Target => Get("target", p => Mathf.Min(Mathf.Abs(p.magnitude - 38) - 7, p.magnitude - 15));
        /// <summary>Triangle pointing up.</summary>
        public static Sprite Triangle => Get("tri", p => Tri(p, new Vector2(0, 46), new Vector2(-46, -34), new Vector2(46, -34)) - 4);
        /// <summary>Clockwise circular arrow.</summary>
        public static Sprite RotateArrow => Get("rot", p =>
        {
            float ring = Mathf.Abs(p.magnitude - 36) - 9;
            float ang = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg; // gap on the upper-right quadrant
            float gap = (ang > 15 && ang < 85) ? 1e3f : 0;
            float arc = Mathf.Max(ring, gap > 0 ? 9 : -1e3f);
            // Arrow head at the end of the arc (85°, top), pointing clockwise (to the right).
            var tip = Tri(p, new Vector2(30, 36), new Vector2(4, 60), new Vector2(4, 12));
            return Mathf.Min(arc, tip - 2);
        });

        static Sprite Get(string key, Func<Vector2, float> sdf, Vector4 border = default)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { name = key, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float d = sdf(new Vector2(x + 0.5f - H, y + 0.5f - H));
                    byte a = (byte)(Mathf.Clamp01(0.5f - d) * 255);
                    px[y * S + x] = new Color32(255, 255, 255, a);
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            s = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, border);
            s.name = key;
            cache[key] = s;
            return s;
        }

        // --- SDF primitives
        static float Box(Vector2 p, float hx, float hy, float r)
        {
            var q = new Vector2(Mathf.Abs(p.x) - hx + r, Mathf.Abs(p.y) - hy + r);
            return Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - r;
        }

        static float Seg(Vector2 p, Vector2 a, Vector2 b)
        {
            var pa = p - a; var ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude;
        }

        /// <summary>Signed distance to a triangle (any winding).</summary>
        static float Tri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d = Mathf.Min(Seg(p, a, b), Mathf.Min(Seg(p, b, c), Seg(p, c, a)));
            float s1 = Cross2(b - a, p - a), s2 = Cross2(c - b, p - b), s3 = Cross2(a - c, p - c);
            bool inside = (s1 >= 0 && s2 >= 0 && s3 >= 0) || (s1 <= 0 && s2 <= 0 && s3 <= 0);
            return inside ? -d : d;
        }

        static float Cross2(Vector2 u, Vector2 v) => u.x * v.y - u.y * v.x;
    }
}
