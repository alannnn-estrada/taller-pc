using System.Collections.Generic;
using UnityEngine;

namespace Taller
{
    /// <summary>Marks a renderer that keeps its own look when its part is highlighted (LEDs, dust).</summary>
    public class NoGlow : MonoBehaviour { }

    /// <summary>Procedural building blocks: primitives, tubes, materials and textures. Nothing here needs art files.</summary>
    public static class Gen
    {
        static readonly Dictionary<string, Material> Cache = new();
        static Mesh cube, cylinder, sphere;
        public static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        public static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        // ---- materials ----

        static Material Template(string name) => new(Resources.Load<Material>("Taller/" + name));

        public static Material Mat(Color color, float metallic = 0f, float smooth = 0.4f, float emission = 0f, Texture tex = null)
        {
            string key = $"{color}|{metallic}|{smooth}|{emission}|{(tex ? tex.name : "")}";
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            m = Template("TLit");
            m.SetColor(BaseColorId, color);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smooth);
            m.SetColor(EmissionId, color * emission);
            if (tex != null) m.SetTexture("_BaseMap", tex);
            return Cache[key] = m;
        }

        public static Material Glass(Color tint, float edge = 0.5f) =>
            Cached("glass" + tint + edge, () =>
            {
                var m = Template("TGlass");
                m.SetColor("_Tint", tint);
                m.SetFloat("_EdgeAlpha", edge);
                return m;
            });

        public static Material Alpha(Texture tex) =>
            Cached("alpha" + tex.name, () =>
            {
                var m = Template("TLitTransparent");
                m.SetTexture("_BaseMap", tex);
                m.SetColor(BaseColorId, Color.white);
                return m;
            });

        static Material Cached(string key, System.Func<Material> make)
        {
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            return Cache[key] = make();
        }

        // ---- primitives ----

        static Mesh BuiltinMesh(PrimitiveType type)
        {
            var go = GameObject.CreatePrimitive(type);
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(go);
            return mesh;
        }

        static Mesh CubeMesh => cube != null ? cube : cube = BuiltinMesh(PrimitiveType.Cube);
        static Mesh CylinderMesh => cylinder != null ? cylinder : cylinder = BuiltinMesh(PrimitiveType.Cylinder);
        static Mesh SphereMesh => sphere != null ? sphere : sphere = BuiltinMesh(PrimitiveType.Sphere);

        static Transform Make(Mesh mesh, Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, Quaternion? rot)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (rot.HasValue) go.transform.localRotation = rot.Value;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        public static Transform Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, Quaternion? rot = null) =>
            Make(CubeMesh, parent, name, pos, size, mat, rot);

        /// <summary>Cylinder whose axis is Y by default; size is (diameter, length, diameter) with length being full height.</summary>
        public static Transform Cyl(Transform parent, string name, Vector3 pos, float diameter, float length, Material mat, Quaternion? rot = null) =>
            Make(CylinderMesh, parent, name, pos, new Vector3(diameter, length / 2f, diameter), mat, rot);

        public static Transform Ball(Transform parent, string name, Vector3 pos, float diameter, Material mat) =>
            Make(SphereMesh, parent, name, pos, Vector3.one * diameter, mat, null);

        public static Transform Mesh(Transform parent, string name, Mesh mesh, Material mat, Vector3? pos = null)
        {
            var t = Make(mesh, parent, name, pos ?? Vector3.zero, Vector3.one, mat, null);
            return t;
        }

        public static void NoHighlight(Transform t)
        {
            if (t.GetComponent<NoGlow>() == null) t.gameObject.AddComponent<NoGlow>();
        }

        public static TextMesh Label(Transform parent, string text, float height, Color color, Vector3 pos, Quaternion? rot = null)
        {
            var go = new GameObject("Label", typeof(TextMesh), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot ?? Quaternion.Euler(0, 180, 0);
            var font = Resources.Load<Font>("Fonts/BarlowCondensed-Bold");
            var tm = go.GetComponent<TextMesh>();
            tm.font = font;
            tm.text = text;
            tm.fontSize = 64;
            tm.characterSize = height / 64f * 6f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            NoHighlight(go.transform);
            return tm;
        }

        // ---- tubes (cables) ----

        public static Vector3[] Curve(IList<Vector3> ctrl, int perSegment = 8)
        {
            var pts = new List<Vector3>();
            for (int i = 0; i < ctrl.Count - 1; i++)
            {
                var p0 = ctrl[Mathf.Max(i - 1, 0)];
                var p1 = ctrl[i];
                var p2 = ctrl[i + 1];
                var p3 = ctrl[Mathf.Min(i + 2, ctrl.Count - 1)];
                for (int s = 0; s < perSegment; s++)
                {
                    float t = s / (float)perSegment, t2 = t * t, t3 = t2 * t;
                    pts.Add(0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
                }
            }
            pts.Add(ctrl[ctrl.Count - 1]);
            return pts.ToArray();
        }

        public static Mesh Tube(IList<Vector3> pts, float radius, int sides = 8)
        {
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var tris = new List<int>();
            var up = Vector3.up;
            for (int i = 0; i < pts.Count; i++)
            {
                var dir = (pts[Mathf.Min(i + 1, pts.Count - 1)] - pts[Mathf.Max(i - 1, 0)]).normalized;
                if (dir.sqrMagnitude < 1e-8f) dir = Vector3.right;
                if (Mathf.Abs(Vector3.Dot(dir, up)) > 0.95f) up = Vector3.forward;
                var side = Vector3.Cross(dir, up).normalized;
                up = Vector3.Cross(side, dir).normalized;
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    var n = side * Mathf.Cos(a) + up * Mathf.Sin(a);
                    verts.Add(pts[i] + n * radius);
                    normals.Add(n);
                }
            }
            for (int i = 0; i < pts.Count - 1; i++)
                for (int s = 0; s < sides; s++)
                {
                    int a = i * sides + s, b = i * sides + (s + 1) % sides, c = a + sides, d = b + sides;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            var mesh = new Mesh { name = "Tube" };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // ---- textures ----

        public static Texture2D Pcb(int size, int seed, Color baseColor, Color trace)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "Pcb" + seed + baseColor, wrapMode = TextureWrapMode.Repeat };
            var px = new Color[size * size];
            for (int i = 0; i < px.Length; i++) px[i] = baseColor;
            var rnd = new System.Random(seed);
            for (int n = 0; n < size / 3; n++)
            {
                int x = rnd.Next(size), y = rnd.Next(size), len = rnd.Next(size / 12, size / 3);
                bool horizontal = rnd.Next(2) == 0;
                for (int k = 0; k < len; k++)
                {
                    int xx = horizontal ? (x + k) % size : x, yy = horizontal ? y : (y + k) % size;
                    px[yy * size + xx] = trace;
                    if (size > 256) px[((yy + 1) % size) * size + xx] = trace;
                }
                int pad = 2;
                for (int dy = -pad; dy <= pad; dy++)
                    for (int dx = -pad; dx <= pad; dx++)
                        px[((y + dy + size) % size) * size + (x + dx + size) % size] = Color.Lerp(trace, Color.white, 0.4f);
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        public static Texture2D Grill(int size, Color background, Color hole)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "Grill" + background, wrapMode = TextureWrapMode.Repeat };
            int cell = size / 16;
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x % cell) - cell / 2f + 0.5f, dy = (y % cell) - cell / 2f + 0.5f;
                    px[y * size + x] = dx * dx + dy * dy < cell * cell * 0.13f ? hole : background;
                }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        public static Texture2D Dust(int size = 128)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "DustPuff", wrapMode = TextureWrapMode.Clamp };
            var rnd = new System.Random(11);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x / (size - 1f) * 2f - 1f, dy = y / (size - 1f) * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float noise = Mathf.PerlinNoise(x * 0.09f + 4f, y * 0.09f + 9f) * 0.7f + (float)rnd.NextDouble() * 0.3f;
                    float a = Mathf.Clamp01(1f - d) * Mathf.Lerp(0.35f, 1f, noise);
                    px[y * size + x] = new Color(0.62f, 0.6f, 0.57f, a * a * 1.4f);
                }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        public static Texture2D Radial(int size, Color inner, Color outer)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Radial", wrapMode = TextureWrapMode.Clamp };
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x / (size - 1f) * 2f - 1f, dy = y / (size - 1f) * 2f - 1f;
                    px[y * size + x] = Color.Lerp(inner, outer, Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy)));
                }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        public static Color Hex(int rgb) => new(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
    }
}
