using System;
using System.Collections.Generic;
using UnityEngine;

namespace Taller
{
    /// <summary>Icons and shapes drawn at startup with distance functions, so the UI needs no image files.</summary>
    public static class Icons
    {
        const int N = 128;
        static readonly Dictionary<string, Sprite> Cache = new();

        public static Sprite Star => Get("star", (x, y) => Poly(x, y, StarPoints(64, 66, 54, 23)));
        public static Sprite StarRing => Get("starring", (x, y) => Ring(x, y, StarPoints(64, 66, 54, 23), 5f));
        public static Sprite Lock => Get("lock", (x, y) => Max(RoundRect(x, y, 30, 18, 98, 66, 10), Arc(x, y, 64, 66, 24, 7f, 0f, 180f)));
        public static Sprite Power => Get("power", (x, y) => Max(Arc(x, y, 64, 60, 36, 9f, 120f, 420f), Seg(x, y, 64, 62, 64, 112, 9f)));
        public static Sprite Bulb => Get("bulb", (x, y) => Max(Disc(x, y, 64, 78, 33), Max(RoundRect(x, y, 50, 18, 78, 42, 5), Seg(x, y, 52, 14, 76, 14, 5f))));
        public static Sprite Close => Get("close", (x, y) => Max(Seg(x, y, 34, 34, 94, 94, 8f), Seg(x, y, 34, 94, 94, 34, 8f)));
        public static Sprite Play => Get("play", (x, y) => Poly(x, y, new[] { new Vector2(40, 24), new Vector2(104, 64), new Vector2(40, 104) }));
        public static Sprite Back => Get("back", (x, y) => Max(Seg(x, y, 84, 28, 42, 64, 9f), Seg(x, y, 42, 64, 84, 100, 9f)));
        public static Sprite Check => Get("check", (x, y) => Max(Seg(x, y, 30, 66, 54, 42, 10f), Seg(x, y, 54, 42, 100, 92, 10f)));
        public static Sprite Menu => Get("menu", (x, y) => Max(Seg(x, y, 28, 40, 100, 40, 8f), Max(Seg(x, y, 28, 64, 100, 64, 8f), Seg(x, y, 28, 88, 100, 88, 8f))));
        public static Sprite List => Get("list", (x, y) => Max(Max(Disc(x, y, 30, 38, 7), Seg(x, y, 50, 38, 102, 38, 7f)), Max(Max(Disc(x, y, 30, 64, 7), Seg(x, y, 50, 64, 102, 64, 7f)), Max(Disc(x, y, 30, 90, 7), Seg(x, y, 50, 90, 102, 90, 7f)))));
        public static Sprite Eye => Get("eye", (x, y) => Max(EllipseRing(x, y, 64, 64, 48, 28, 8f), Disc(x, y, 64, 64, 14)));
        public static Sprite Cube => Get("cube", (x, y) => Max(Ring(x, y, HexPoints(64, 64, 46), 7f), Max(Seg(x, y, 64, 64, 64, 110, 7f), Max(Seg(x, y, 64, 64, 24, 41, 7f), Seg(x, y, 64, 64, 104, 41, 7f)))));
        public static Sprite Shield => Get("shield", (x, y) => Poly(x, y, new[] { new Vector2(64, 112), new Vector2(26, 92), new Vector2(26, 36), new Vector2(64, 20), new Vector2(102, 36), new Vector2(102, 92) }));
        public static Sprite Sound => Get("sound", (x, y) => Max(Poly(x, y, new[] { new Vector2(22, 48), new Vector2(46, 48), new Vector2(70, 28), new Vector2(70, 100), new Vector2(46, 80), new Vector2(22, 80) }), Max(Arc(x, y, 72, 64, 24, 7f, -50f, 50f), Arc(x, y, 72, 64, 40, 7f, -50f, 50f))));
        public static Sprite Mute => Get("mute", (x, y) => Max(Poly(x, y, new[] { new Vector2(22, 48), new Vector2(46, 48), new Vector2(70, 28), new Vector2(70, 100), new Vector2(46, 80), new Vector2(22, 80) }), Max(Seg(x, y, 84, 48, 112, 80, 7f), Seg(x, y, 84, 80, 112, 48, 7f))));
        public static Sprite Refresh => Get("refresh", (x, y) => Max(Arc(x, y, 64, 64, 36, 9f, 40f, 330f), Poly(x, y, new[] { new Vector2(86, 112), new Vector2(86, 80), new Vector2(116, 96) })));
        public static Sprite Warning => Get("warn", (x, y) => Max(Ring(x, y, new[] { new Vector2(64, 18), new Vector2(112, 104), new Vector2(16, 104) }, 8f), Max(Seg(x, y, 64, 48, 64, 76, 8f), Disc(x, y, 64, 90, 6))));
        public static Sprite Gear => Get("gear", (x, y) =>
        {
            float a = Arc(x, y, 64, 64, 30, 20f, 0f, 360f);
            for (int i = 0; i < 8; i++)
            {
                float ang = i * 45f * Mathf.Deg2Rad;
                a = Max(a, Seg(x, y, 64 + Mathf.Cos(ang) * 34, 64 + Mathf.Sin(ang) * 34, 64 + Mathf.Cos(ang) * 52, 64 + Mathf.Sin(ang) * 52, 17f));
            }
            return a;
        });
        public static Sprite Hand => Get("hand", (x, y) =>
            Max(Max(RoundRect(x, y, 38, 58, 60, 120, 11), RoundRect(x, y, 32, 14, 102, 74, 24)),
                Max(Max(RoundRect(x, y, 60, 56, 76, 84, 8), RoundRect(x, y, 74, 52, 90, 80, 8)), Max(RoundRect(x, y, 88, 48, 104, 76, 8), RoundRect(x, y, 14, 34, 46, 58, 10)))));
        public static Sprite Book => Get("book", (x, y) => Max(Max(RoundRect(x, y, 22, 14, 40, 114, 6), Max(Seg(x, y, 26, 18, 100, 18, 9f), Seg(x, y, 26, 110, 100, 110, 9f))),
            Max(Max(Seg(x, y, 100, 18, 100, 110, 9f), Seg(x, y, 58, 84, 86, 84, 7f)), Seg(x, y, 58, 58, 86, 58, 7f))));
        public static Sprite Dot => Get("dot", (x, y) => Disc(x, y, 64, 64, 60));

        // ---- shape functions: return alpha 0..1 for a pixel ----

        static float Cover(float signedDistance) => Mathf.Clamp01(0.5f + signedDistance);

        static float Max(float a, float b) => a > b ? a : b;

        static float Disc(float x, float y, float cx, float cy, float r) => Cover(r - Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy)));

        static float Seg(float x, float y, float ax, float ay, float bx, float by, float width)
        {
            var p = new Vector2(x, y);
            var a = new Vector2(ax, ay);
            var ab = new Vector2(bx, by) - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f));
            return Cover(width / 2f - Vector2.Distance(p, a + ab * t));
        }

        static float RoundRect(float x, float y, float x0, float y0, float x1, float y1, float r)
        {
            float cx = Mathf.Clamp(x, x0 + r, x1 - r), cy = Mathf.Clamp(y, y0 + r, y1 - r);
            return Cover(r - Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy)));
        }

        static float EllipseRing(float x, float y, float cx, float cy, float rx, float ry, float width)
        {
            float d = Mathf.Sqrt(Mathf.Pow((x - cx) / rx, 2f) + Mathf.Pow((y - cy) / ry, 2f));
            return Cover(width / 2f - Mathf.Abs(d - 1f) * Mathf.Min(rx, ry));
        }

        static float Arc(float x, float y, float cx, float cy, float r, float width, float fromDeg, float toDeg)
        {
            float ang = Mathf.Atan2(y - cy, x - cx) * Mathf.Rad2Deg;
            float from = fromDeg, to = toDeg;
            float a = Mathf.Repeat(ang - from, 360f);
            float span = Mathf.Repeat(to - from, 360f);
            if (span == 0f) span = 360f;
            float radial = width / 2f - Mathf.Abs(Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy)) - r);
            if (a <= span) return Cover(radial);
            // round caps at both ends
            var capA = new Vector2(cx + Mathf.Cos(from * Mathf.Deg2Rad) * r, cy + Mathf.Sin(from * Mathf.Deg2Rad) * r);
            var capB = new Vector2(cx + Mathf.Cos(to * Mathf.Deg2Rad) * r, cy + Mathf.Sin(to * Mathf.Deg2Rad) * r);
            var p = new Vector2(x, y);
            return Cover(width / 2f - Mathf.Min(Vector2.Distance(p, capA), Vector2.Distance(p, capB)));
        }

        static float EdgeDistance(float x, float y, IList<Vector2> pts)
        {
            float best = float.MaxValue;
            var p = new Vector2(x, y);
            for (int i = 0; i < pts.Count; i++)
            {
                var a = pts[i];
                var b = pts[(i + 1) % pts.Count];
                var ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f));
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return best;
        }

        static bool Inside(float x, float y, IList<Vector2> pts)
        {
            bool inside = false;
            for (int i = 0, j = pts.Count - 1; i < pts.Count; j = i++)
                if ((pts[i].y > y) != (pts[j].y > y) && x < (pts[j].x - pts[i].x) * (y - pts[i].y) / (pts[j].y - pts[i].y) + pts[i].x)
                    inside = !inside;
            return inside;
        }

        static float Poly(float x, float y, IList<Vector2> pts)
        {
            float d = EdgeDistance(x, y, pts);
            return Inside(x, y, pts) ? Cover(d) : Cover(-d);
        }

        static float Ring(float x, float y, IList<Vector2> pts, float width) => Cover(width / 2f - EdgeDistance(x, y, pts));

        static Vector2[] StarPoints(float cx, float cy, float outer, float inner)
        {
            var pts = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = (90f + i * 36f) * Mathf.Deg2Rad;
                float r = i % 2 == 0 ? outer : inner;
                pts[i] = new Vector2(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r);
            }
            return pts;
        }

        static Vector2[] HexPoints(float cx, float cy, float r)
        {
            var pts = new Vector2[6];
            for (int i = 0; i < 6; i++)
            {
                float a = (90f + i * 60f) * Mathf.Deg2Rad;
                pts[i] = new Vector2(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r);
            }
            return pts;
        }

        static Sprite Get(string key, Func<float, float, float> alpha)
        {
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Icon_" + key };
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                    px[y * N + x] = new Color(1f, 1f, 1f, alpha(x + 0.5f, y + 0.5f));
            tex.SetPixels(px);
            tex.Apply();
            return Cache[key] = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
