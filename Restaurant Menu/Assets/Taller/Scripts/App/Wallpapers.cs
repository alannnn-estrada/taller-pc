using System.Collections.Generic;
using UnityEngine;

namespace Taller
{
    /// <summary>The desktop picture each customer has on the monitor once the PC works: little drawings made in code, with a few winks to geek culture.</summary>
    public static class Wallpapers
    {
        const int W = 128, H = 72;
        static readonly Dictionary<int, Texture2D> Cache = new();

        /// <summary>Extra pictures the player earns with stars and can choose instead of the customer's.</summary>
        public static readonly UnlockItem[] Extras =
        {
            new UnlockItem { key = "rain", name = "Lluvia verde", stars = 4 },
            new UnlockItem { key = "rebound", name = "Rebote", stars = 7 },
            new UnlockItem { key = "relic", name = "Reliquia dorada", stars = 10 },
            new UnlockItem { key = "maze", name = "Laberinto", stars = 13 },
        };

        /// <summary>0 = the customer's own picture.</summary>
        public static int Choice => PlayerPrefs.GetInt("taller.wall", 0);

        public static void Choose(int index) => PlayerPrefs.SetInt("taller.wall", index);

        public static bool Open(int index) => index == 0 || Unlocks.TotalStars >= Extras[index - 1].stars;

        /// <summary>The picture number to draw for a level, honouring the player's choice when it is unlocked.</summary>
        public static int Active(int level) => Choice > 0 && Choice <= Extras.Length && Open(Choice) ? 100 + Choice : level;

        public static Texture2D For(int level)
        {
            if (Cache.TryGetValue(level, out var cached) && cached != null) return cached;
            var px = new Color32[W * H];
            switch (level)
            {
                case 1: Cat(px); break;
                case 2: Flowers(px); break;
                case 3: Space(px); break;
                case 4: Synthwave(px); break;
                case 5: Invaders(px); break;
                case 6: Timeline(px); break;
                case 101: Rain(px); break;
                case 102: Rebound(px); break;
                case 103: Relic(px); break;
                case 104: Maze(px); break;
                default: Mountains(px); break;
            }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { name = "Wallpaper" + level, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px);
            tex.Apply();
            return Cache[level] = tex;
        }

        // ---- drawing helpers ----

        static void Fill(Color32[] px, Color32 top, Color32 bottom)
        {
            for (int y = 0; y < H; y++)
            {
                var c = Color32.Lerp(bottom, top, y / (float)(H - 1));
                for (int x = 0; x < W; x++) px[y * W + x] = c;
            }
        }

        static void Dot(Color32[] px, int cx, int cy, float r, Color32 c)
        {
            for (int y = Mathf.Max(0, (int)(cy - r)); y <= Mathf.Min(H - 1, (int)(cy + r)); y++)
                for (int x = Mathf.Max(0, (int)(cx - r)); x <= Mathf.Min(W - 1, (int)(cx + r)); x++)
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r) px[y * W + x] = c;
        }

        static void Oval(Color32[] px, int cx, int cy, float rx, float ry, Color32 c)
        {
            for (int y = Mathf.Max(0, (int)(cy - ry)); y <= Mathf.Min(H - 1, (int)(cy + ry)); y++)
                for (int x = Mathf.Max(0, (int)(cx - rx)); x <= Mathf.Min(W - 1, (int)(cx + rx)); x++)
                {
                    float dx = (x - cx) / rx, dy = (y - cy) / ry;
                    if (dx * dx + dy * dy <= 1f) px[y * W + x] = c;
                }
        }

        static void Rect(Color32[] px, int x0, int y0, int x1, int y1, Color32 c)
        {
            for (int y = Mathf.Max(0, y0); y <= Mathf.Min(H - 1, y1); y++)
                for (int x = Mathf.Max(0, x0); x <= Mathf.Min(W - 1, x1); x++) px[y * W + x] = c;
        }

        static void Line(Color32[] px, float x0, float y0, float x1, float y1, Color32 c)
        {
            int steps = (int)Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)) + 1;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                int x = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t)), y = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t));
                if (x >= 0 && x < W && y >= 0 && y < H) px[y * W + x] = c;
            }
        }

        static void Tri(Color32[] px, Vector2 a, Vector2 b, Vector2 c, Color32 col)
        {
            int minX = Mathf.Max(0, (int)Mathf.Min(a.x, Mathf.Min(b.x, c.x))), maxX = Mathf.Min(W - 1, (int)Mathf.Max(a.x, Mathf.Max(b.x, c.x)));
            int minY = Mathf.Max(0, (int)Mathf.Min(a.y, Mathf.Min(b.y, c.y))), maxY = Mathf.Min(H - 1, (int)Mathf.Max(a.y, Mathf.Max(b.y, c.y)));
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    var p = new Vector2(x, y);
                    float d1 = Sign(p, a, b), d2 = Sign(p, b, c), d3 = Sign(p, c, a);
                    bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
                    if (!(neg && pos)) px[y * W + x] = col;
                }
        }

        static float Sign(Vector2 p1, Vector2 p2, Vector2 p3) => (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);

        static Color32 C(int hex) => new Color32((byte)((hex >> 16) & 255), (byte)((hex >> 8) & 255), (byte)(hex & 255), 255);

        // ---- pictures ----

        static void Cat(Color32[] px)
        {
            Fill(px, C(0xF6C177), C(0xE9946B));
            Rect(px, 0, 0, W - 1, 10, C(0x7A563B));
            var fur = C(0x8D8D95);
            Tri(px, new Vector2(40, 40), new Vector2(46, 62), new Vector2(58, 48), fur);
            Tri(px, new Vector2(88, 40), new Vector2(82, 62), new Vector2(70, 48), fur);
            Tri(px, new Vector2(44, 44), new Vector2(47, 56), new Vector2(54, 48), C(0xE9A7B0));
            Tri(px, new Vector2(84, 44), new Vector2(81, 56), new Vector2(74, 48), C(0xE9A7B0));
            Oval(px, 64, 34, 28, 20, fur);
            Oval(px, 52, 38, 6, 5, C(0xF2D13D));
            Oval(px, 76, 38, 6, 5, C(0xF2D13D));
            Rect(px, 51, 34, 52, 42, C(0x1E1B18));
            Rect(px, 75, 34, 76, 42, C(0x1E1B18));
            Tri(px, new Vector2(61, 29), new Vector2(67, 29), new Vector2(64, 25), C(0xE58F9B));
            Line(px, 56, 26, 38, 30, C(0xF4EBD8)); Line(px, 56, 24, 38, 22, C(0xF4EBD8));
            Line(px, 72, 26, 90, 30, C(0xF4EBD8)); Line(px, 72, 24, 90, 22, C(0xF4EBD8));
            Oval(px, 64, 13, 30, 5, C(0x8D8D95));
        }

        static void Flowers(Color32[] px)
        {
            Fill(px, C(0xFFF3DC), C(0xF3D9B1));
            var rnd = new System.Random(3);
            Color32[] petals = { C(0xE9788A), C(0xF29E4C), C(0xB48EAD), C(0xF4EBD8) };
            for (int i = 0; i < 12; i++)
            {
                int cx = 8 + rnd.Next(W - 16), cy = 10 + rnd.Next(H - 20);
                var petal = petals[rnd.Next(petals.Length)];
                for (int k = 0; k < 6; k++)
                {
                    float a = k * Mathf.PI / 3f;
                    Dot(px, cx + (int)(Mathf.Cos(a) * 5), cy + (int)(Mathf.Sin(a) * 5), 3.4f, petal);
                }
                Dot(px, cx, cy, 3f, C(0xF2D13D));
            }
        }

        static void Space(Color32[] px)
        {
            Fill(px, C(0x0B1230), C(0x2A1B5C));
            var rnd = new System.Random(8);
            for (int i = 0; i < 70; i++) px[rnd.Next(H) * W + rnd.Next(W)] = C(rnd.Next(2) == 0 ? 0xFFFFFF : 0xB9C8FF);
            Dot(px, 90, 40, 17, C(0xC97B4A));
            Dot(px, 85, 45, 10, C(0xA9633A));
            Oval(px, 90, 40, 29, 4, C(0xE8C9A0));
            Dot(px, 90, 40, 14f, C(0xC97B4A));
            Tri(px, new Vector2(20, 22), new Vector2(34, 26), new Vector2(20, 30), C(0xDDE3EA));
            Line(px, 14, 26, 20, 26, C(0xFFB347));
        }

        static void Synthwave(Color32[] px)
        {
            Fill(px, C(0x2B0F54), C(0xFF5C8A));
            Dot(px, 64, 36, 20, C(0xFFD166));
            for (int i = 0; i < 6; i++) Rect(px, 40, 18 + i * 4, 88, 18 + i * 4 + i / 2, C(0x6A1B76));
            Rect(px, 0, 0, W - 1, 24, C(0x14072B));
            for (int i = 0; i < 9; i++) Line(px, 64 + (i - 4) * 4, 24, 64 + (i - 4) * 18, 0, C(0xFF4FD8));
            for (int i = 0; i < 5; i++) Line(px, 0, 22 - i * i, W - 1, 22 - i * i, C(0xFF4FD8));
        }

        static void Invaders(Color32[] px)
        {
            Fill(px, C(0x05060A), C(0x0B1020));
            string[] shape =
            {
                "00100000100", "00010001000", "00111111100", "01101110110", "11111111111", "10111111101", "10100000101", "00011011000",
            };
            Color32[] colors = { C(0x7CFC5C), C(0xFF6B6B), C(0x6BD6FF) };
            for (int n = 0; n < 6; n++)
            {
                int ox = 10 + (n % 3) * 38, oy = 42 - (n / 3) * 22;
                var color = colors[(n + n / 3) % 3];
                for (int y = 0; y < 8; y++)
                    for (int x = 0; x < 11; x++)
                        if (shape[7 - y][x] == '1') Rect(px, ox + x * 2, oy + y * 2, ox + x * 2 + 1, oy + y * 2 + 1, color);
            }
            Rect(px, 60, 4, 67, 6, C(0x7CFC5C)); Rect(px, 62, 7, 65, 9, C(0x7CFC5C));
        }

        static void Timeline(Color32[] px)
        {
            Fill(px, C(0x1B1F2A), C(0x232838));
            var rnd = new System.Random(5);
            Color32[] clips = { C(0x4DA3FF), C(0xFF7A59), C(0x7BD88F), C(0xC792EA) };
            for (int track = 0; track < 5; track++)
            {
                int y = 6 + track * 12, x = 4;
                while (x < W - 10)
                {
                    int len = 10 + rnd.Next(26);
                    Rect(px, x, y, Mathf.Min(W - 4, x + len), y + 8, clips[rnd.Next(clips.Length)]);
                    x += len + 3 + rnd.Next(6);
                }
            }
            Rect(px, 76, 2, 77, H - 3, C(0xFF4D4D));
            Tri(px, new Vector2(72, H - 3), new Vector2(81, H - 3), new Vector2(76, H - 9), C(0xFF4D4D));
        }

        static void Mountains(Color32[] px)
        {
            Fill(px, C(0xFFC38B), C(0x6FB1D6));
            Dot(px, 96, 52, 9, C(0xFFF2B3));
            Tri(px, new Vector2(-10, 8), new Vector2(40, 8), new Vector2(15, 48), C(0x4E6E81));
            Tri(px, new Vector2(30, 8), new Vector2(100, 8), new Vector2(66, 56), C(0x3B566B));
            Tri(px, new Vector2(80, 8), new Vector2(140, 8), new Vector2(112, 40), C(0x4E6E81));
            Tri(px, new Vector2(58, 40), new Vector2(74, 40), new Vector2(66, 56), C(0xF4F7FA));
            Rect(px, 0, 0, W - 1, 9, C(0x2F4858));
            Dot(px, 20, 62, 5, C(0x1E1B18)); Dot(px, 20, 62, 3, C(0x6FB1D6));
        }

        static void Rain(Color32[] px)
        {
            Fill(px, C(0x001A08), C(0x000A03));
            var rnd = new System.Random(11);
            for (int x = 2; x < W; x += 4)
            {
                int head = 10 + rnd.Next(H - 10), len = 12 + rnd.Next(28);
                for (int i = 0; i < len; i++)
                {
                    int y = head + i;
                    if (y >= H || rnd.Next(5) == 0) continue;
                    float fade = 1f - i / (float)len;
                    var c = i == len - 1 ? C(0xD9FFE0) : new Color32(0, (byte)(60 + 195 * fade), (byte)(20 * fade), 255);
                    Rect(px, x, y, x + 1, y, c);
                    if (rnd.Next(2) == 0) Rect(px, x + 2, y, x + 2, y, new Color32(0, (byte)(40 * fade), 0, 255));
                }
            }
        }

        static void Rebound(Color32[] px)
        {
            Fill(px, C(0x0B0D1A), C(0x0B0D1A));
            for (int y = 2; y < H; y += 6) Rect(px, 63, y, 64, y + 2, C(0xF4F7FA));
            Rect(px, 8, 22, 11, 46, C(0xF4F7FA));
            Rect(px, 116, 30, 119, 54, C(0xF4F7FA));
            Rect(px, 82, 44, 86, 48, C(0xF4F7FA));
            for (int i = 1; i <= 4; i++) Rect(px, 82 - i * 4, 44 - i * 2, 86 - i * 4, 48 - i * 2, new Color32((byte)(244 / (i + 1)), (byte)(247 / (i + 1)), (byte)(250 / (i + 1)), 255));
            Rect(px, 0, 0, W - 1, 1, C(0xF4F7FA));
            Rect(px, 0, H - 2, W - 1, H - 1, C(0xF4F7FA));
        }

        static void Relic(Color32[] px)
        {
            Fill(px, C(0x0F2A3A), C(0x04101A));
            for (int r = 34; r > 0; r -= 6) Dot(px, 64, 34, r, new Color32((byte)(15 + (34 - r) * 2), (byte)(42 + (34 - r) * 3), (byte)(58 + (34 - r) * 2), 255));
            var gold = C(0xF2C14E);
            Tri(px, new Vector2(64, 62), new Vector2(49, 37), new Vector2(79, 37), gold);
            Tri(px, new Vector2(49, 37), new Vector2(34, 12), new Vector2(64, 12), gold);
            Tri(px, new Vector2(79, 37), new Vector2(64, 12), new Vector2(94, 12), gold);
        }

        static void Maze(Color32[] px)
        {
            Fill(px, C(0x00001A), C(0x00001A));
            var wall = C(0x2A3BD8);
            Rect(px, 4, 4, W - 5, 6, wall); Rect(px, 4, H - 7, W - 5, H - 5, wall);
            Rect(px, 4, 4, 6, H - 5, wall); Rect(px, W - 7, 4, W - 5, H - 5, wall);
            Rect(px, 20, 18, 50, 20, wall); Rect(px, 78, 18, 108, 20, wall);
            Rect(px, 20, 50, 50, 52, wall); Rect(px, 78, 50, 108, 52, wall);
            Rect(px, 62, 24, 64, 48, wall);
            for (int x = 12; x < W - 10; x += 8) { Dot(px, x, 12, 1, C(0xF4D8A8)); Dot(px, x, H - 13, 1, C(0xF4D8A8)); }
            Dot(px, 36, 36, 8, C(0xFFE24D));
            Tri(px, new Vector2(36, 36), new Vector2(46, 42), new Vector2(46, 30), C(0x00001A));
            Oval(px, 92, 36, 8, 8, C(0xFF4D4D));
            Rect(px, 84, 26, 100, 36, C(0xFF4D4D));
            Rect(px, 87, 38, 90, 42, C(0xFFFFFF)); Rect(px, 95, 38, 98, 42, C(0xFFFFFF));
            Rect(px, 89, 39, 90, 41, C(0x2A3BD8)); Rect(px, 97, 39, 98, 41, C(0x2A3BD8));
        }
    }
}
