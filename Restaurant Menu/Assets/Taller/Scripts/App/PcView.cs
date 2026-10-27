using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Taller
{
    /// <summary>
    /// The 3D desktop PC, built from primitives and driven by a PcSim: every piece the rules talk about exists as geometry
    /// that moves, spins, gathers dust or comes loose.
    /// Axes: x runs front (+) to rear (-), y is up, z points at the viewer through the glass side panel.
    /// </summary>
    public class PcView : MonoBehaviour
    {
        public readonly Dictionary<PartId, PcPart> parts = new();
        public Transform root;
        public Camera viewCamera;
        public bool hotspotsOn = true;
        public PartId? guide;
        GameObject deskGroup, wallGroup;

        // ---- rigs ----

        class FanRig
        {
            public Transform rotor;
            public PartId part;
            public float speed;
            public float rpm = 900f;
            public Func<float> dust;
            public Func<bool> spins;
            public Renderer dustRenderer;
            public MaterialPropertyBlock dustBlock = new MaterialPropertyBlock();
            public readonly List<Renderer> leds = new();
        }

        class CableRig
        {
            public MeshFilter filter;
            public Mesh mesh;
            public Vector3[] head;
            public Vector3 plugged, loose;
            public Transform end;
            public float t = 1f;
            public float lastT = -1f;
            public float radius = 0.003f;
            public float lift = 0.03f;
            public Func<float> target;
            public MeshCollider touch;
            public Vector3? drag;
        }

        readonly List<FanRig> fans = new();
        readonly List<CableRig> cables = new();
        CableRig cpuFanCableRig;
        readonly List<Renderer> rgb = new();
        MaterialPropertyBlock ledBlock;

        Fx fx;
        Vector3? panelDrag, ramDrag, diskDrag;
        CableRig powerRig;
        Transform plugT;
        readonly Dictionary<PartId, Vector3> anchors = new();
        public PartId? scrubPart;
        public float scrubProgress;
        Transform diskHand, diskMounted;
        GameObject diskScrews;
        CableRig diskCable;
        float diskSlide;
        Transform panel, rocker, gpuBody, coolerBody, handStick, handNotch, paste, powerLed;
        Collider panelCollider;
        readonly Transform[] stick = new Transform[4];
        readonly Transform[] clipTop = new Transform[4];
        readonly Transform[] clipBottom = new Transform[4];
        readonly Transform[] slotKey = new Transform[4];
        Renderer pasteRenderer;
        float panelT, coolerT = 1f, gpuT = 1f, rockerT = 1f;
        readonly float[] stickT = { 1, 1, 1, 1 };
        readonly float[] stickLoose = new float[4];
        readonly float[] clipT = new float[4];

        // monitor
        Renderer screenRenderer;
        TextMesh screenTitle, screenBody, screenSmall;
        MaterialPropertyBlock screenBlock;
        BootInfo lastBoot;
        float bootTime = 99f;
        bool hasBooted;

        PcSim sim;

        // ---- materials ----

        Material shell, black, darkMetal, steel, alu, gold, white, board, ramPcb, wood, rubber, copper;

        void MakeMaterials()
        {
            shell = Gen.Mat(Gen.Hex(0x9ea6af), 0.35f, 0.4f);
            black = Gen.Mat(Gen.Hex(0x15171c), 0.3f, 0.45f);
            darkMetal = Gen.Mat(Gen.Hex(0x262a31), 0.85f, 0.55f);
            steel = Gen.Mat(Gen.Hex(0x9aa3ad), 1f, 0.6f);
            alu = Gen.Mat(Gen.Hex(0xc2c9d0), 1f, 0.45f);
            gold = Gen.Mat(Gen.Hex(0xd9a441), 1f, 0.75f);
            white = Gen.Mat(Gen.Hex(0xe9e9e3), 0f, 0.35f);
            copper = Gen.Mat(Gen.Hex(0xc4753f), 1f, 0.6f);
            rubber = Gen.Mat(Gen.Hex(0x101114), 0f, 0.15f);
            wood = Gen.Mat(Gen.Hex(0x7a563b), 0f, 0.3f);
            board = Gen.Mat(Color.white, 0f, 0.28f, 0f, Gen.Pcb(512, 3, Gen.Hex(0x0c4f35), Gen.Hex(0x1f9c68)));
            ramPcb = Gen.Mat(Color.white, 0f, 0.28f, 0f, Gen.Pcb(256, 9, Gen.Hex(0x0f5a3b), Gen.Hex(0x2fb37a)));
        }

        // ---- helpers ----

        PcPart Part(PartId id, Transform parent, string name, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var part = go.AddComponent<PcPart>();
            part.id = id;
            parts[id] = part;
            return part;
        }

        static BoxCollider Col(Transform t, Vector3 center, Vector3 size)
        {
            var c = t.gameObject.AddComponent<BoxCollider>();
            c.center = center;
            c.size = size;
            return c;
        }

        static float Smooth(float t) => t * t * (3f - 2f * t);

        static Color Led(float hue, float value = 1f) => Color.HSVToRGB(Mathf.Repeat(hue, 1f), 0.85f, value);

        Transform LedBox(Transform parent, Vector3 pos, Vector3 size)
        {
            var t = Gen.Box(parent, "Led", pos, size, Gen.Mat(Color.white, 0f, 0.2f, 1f));
            Gen.NoHighlight(t);
            rgb.Add(t.GetComponent<Renderer>());
            return t;
        }

        FanRig BuildFan(Transform parent, string name, Vector3 pos, Quaternion rot, float d, bool lit, Func<float> dust, Func<bool> spins, float rpm, bool useModel = true)
        {
            var fan = new GameObject(name).transform;
            fan.SetParent(parent, false);
            fan.localPosition = pos;
            fan.localRotation = rot;
            Transform rotor = null;
            var model = useModel ? ModelKit.Place("fan", fan, Vector3.zero, Quaternion.Euler(-90, 0, 0), new Vector3(d, d, d * 0.3f), "Model") : null;
            if (model != null) rotor = ModelKit.Find(model, "blades_2");
            if (rotor == null)
            {
                if (model != null) Destroy(model.gameObject);
                Gen.Box(fan, "Frame", Vector3.zero, new Vector3(d, d, 0.024f), black);
                Gen.Cyl(fan, "Opening", new Vector3(0, 0, 0.0122f), d * 0.9f, 0.0006f, rubber, Quaternion.Euler(90, 0, 0));
                rotor = new GameObject("Rotor").transform;
                rotor.SetParent(fan, false);
                rotor.localPosition = new Vector3(0, 0, 0.0135f);
                Gen.Cyl(rotor, "Hub", Vector3.zero, d * 0.26f, 0.008f, darkMetal, Quaternion.Euler(90, 0, 0));
                var bladeMat = Gen.Mat(Gen.Hex(0x2a2e36), 0.2f, 0.4f);
                for (int i = 0; i < 7; i++)
                {
                    var arm = new GameObject("Arm").transform;
                    arm.SetParent(rotor, false);
                    arm.localRotation = Quaternion.Euler(0, 0, i * 360f / 7f);
                    var blade = Gen.Box(arm, "Blade", new Vector3(d * 0.29f, 0, 0), new Vector3(d * 0.3f, d * 0.13f, 0.0016f), bladeMat, Quaternion.Euler(28, 0, 0));
                    blade.localRotation = Quaternion.Euler(28f, 0f, 0f);
                }
            }
            else lit = false;
            var owner = fan.GetComponentInParent<PcPart>();
            var rig = new FanRig { rotor = rotor, dust = dust, spins = spins, rpm = rpm, part = owner != null ? owner.id : PartId.Chassis };
            if (lit)
                for (int i = 0; i < 12; i++)
                {
                    float a = i * Mathf.PI * 2f / 12f;
                    var led = LedBox(fan, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * d * 0.46f + new Vector3(0, 0, 0.0121f), new Vector3(d * 0.05f, d * 0.05f, 0.0012f));
                    rig.leds.Add(led.GetComponent<Renderer>());
                }
            var dustQuad = Gen.Box(fan, "Dust", new Vector3(0, 0, model != null ? d * 0.155f : 0.0185f), new Vector3(d * 0.96f, d * 0.96f, 0.0003f), Gen.Alpha(dustTexture));
            Gen.NoHighlight(dustQuad);
            rig.dustRenderer = dustQuad.GetComponent<Renderer>();
            fans.Add(rig);
            return rig;
        }

        Texture2D dustTexture;

        CableRig Cable(string name, Material m, float radius, Vector3[] head, Vector3 plugged, Vector3 loose, Transform end, Func<float> target, float lift = 0.03f, PartId? touch = null)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root, false);
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var rig = new CableRig
            {
                filter = go.GetComponent<MeshFilter>(), head = head, plugged = plugged, loose = loose,
                end = end, radius = radius, target = target, lift = lift, t = target(),
            };
            if (touch.HasValue)
            {
                go.AddComponent<PcPart>().id = touch.Value;
                rig.touch = go.AddComponent<MeshCollider>();
            }
            cables.Add(rig);
            UpdateCable(rig, 0f, true);
            return rig;
        }

        void UpdateCable(CableRig c, float dt, bool force = false)
        {
            c.t = Mathf.MoveTowards(c.t, c.target(), dt * 2.4f);
            if (!force && !c.drag.HasValue && Mathf.Abs(c.t - c.lastT) < 1e-4f) return;
            c.lastT = c.t;
            var e = c.drag ?? Vector3.Lerp(c.loose, c.plugged, Smooth(c.t)) + Vector3.up * Mathf.Sin(c.t * Mathf.PI) * c.lift;
            var ctrl = c.head.Concat(new[] { e }).ToArray();
            if (c.mesh != null) Destroy(c.mesh);
            c.mesh = Gen.Tube(Gen.Curve(ctrl, 6), c.radius, 6);
            c.filter.sharedMesh = c.mesh;
            if (c.touch != null) c.touch.sharedMesh = c.mesh;
            if (c.end != null) c.end.localPosition = e;
        }

        // ---- build ----

        public void Build(PcSim state)
        {
            foreach (var c in cables) if (c.mesh != null) Destroy(c.mesh);
            if (root != null) Destroy(root.gameObject);
            parts.Clear();
            fans.Clear();
            cables.Clear();
            rgb.Clear();
            panelT = 0f; coolerT = 1f; gpuT = 1f; rockerT = 1f;
            Array.Clear(stickLoose, 0, 4);
            Array.Clear(clipT, 0, 4);
            bootTime = 99f;
            hasBooted = false;
            lastBoot = default;
            sim = state;
            ledBlock = new MaterialPropertyBlock();
            screenBlock = new MaterialPropertyBlock();
            dustTexture = Gen.Dust();
            MakeMaterials();
            root = new GameObject("PC").transform;
            root.SetParent(transform, false);
            fx = new Fx(root);
            panelDrag = ramDrag = diskDrag = null;
            scrubPart = null;
            scrubProgress = 0f;

            var lightGo = new GameObject("InnerLight", typeof(Light));
            lightGo.transform.SetParent(root, false);
            lightGo.transform.localPosition = new Vector3(0.05f, 0.3f, 0.38f);
            var inner = lightGo.GetComponent<Light>();
            inner.type = LightType.Point;
            inner.range = 1.4f;
            inner.intensity = 0.3f;
            inner.color = new Color(0.85f, 0.95f, 1f);
            inner.shadows = LightShadows.None;
            BuildDesk();
            BuildCase();
            BuildBoard();
            BuildPsu();
            BuildCooler();
            BuildRam();
            BuildGpu();
            BuildFans();
            BuildFront();
            BuildCables();
            BuildDisk();
            BuildMonitor();
            foreach (var p in parts.Values) p.Collect();
            BuildHotspots();
        }

        /// <summary>In AR the real table replaces the virtual desk.</summary>
        public void SetAr(bool ar)
        {
            if (deskGroup != null) deskGroup.SetActive(!ar);
        }

        // ---- hotspots: pulsing rings that show what can be touched ----

        class Hotspot
        {
            public Transform t;
            public PcPart part;
            public float phase;
        }

        readonly List<Hotspot> hotspots = new();

        static Texture2D ringTexture;

        static Texture2D RingTexture()
        {
            if (ringTexture != null) return ringTexture;
            const int N = 128;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = "HotspotRing", wrapMode = TextureWrapMode.Clamp };
            var ink = new Color(0.12f, 0.1f, 0.09f);
            var orange = Gen.Hex(0xF26B1D);
            var chalk = Gen.Hex(0xFFF8E8);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float r = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(N / 2f, N / 2f)) / (N / 2f);
                    Color c = Color.clear;
                    if (r < 0.2f) c = chalk;
                    else if (r < 0.27f) c = ink;
                    else if (r > 0.62f && r < 0.72f) c = ink;
                    else if (r >= 0.72f && r < 0.9f) c = orange;
                    else if (r >= 0.9f && r < 0.98f) c = ink;
                    if (r > 0.97f) c.a *= Mathf.Clamp01((1f - r) / 0.03f);
                    tex.SetPixel(x, y, c);
                }
            tex.Apply();
            return ringTexture = tex;
        }

        void BuildHotspots()
        {
            hotspots.Clear();
            anchors.Clear();
            var mat = Gen.Alpha(RingTexture());
            int index = 0;
            foreach (var part in parts.Values)
            {
                Vector3 at;
                if (part.id == PartId.Chassis) at = new Vector3(0.15f, 0.468f, 0.06f);
                else if (part.id == PartId.SidePanel) at = Vector3.zero;
                else
                {
                    var col = part.GetComponentInChildren<Collider>();
                    if (col == null) continue;
                    at = root.InverseTransformPoint(col.bounds.center);
                }
                anchors[part.id] = at;
                if (part.id is PartId.Monitor or PartId.Motherboard or PartId.Psu) continue;
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(quad.GetComponent<Collider>());
                quad.name = "Hotspot_" + part.id;
                quad.transform.SetParent(root, false);
                quad.transform.localPosition = at;
                var r = quad.GetComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                quad.AddComponent<NoGlow>();
                hotspots.Add(new Hotspot { t = quad.transform, part = part, phase = index++ * 0.7f });
            }
        }

        void UpdateHotspots(float time)
        {
            if (viewCamera == null) return;
            foreach (var h in hotspots)
            {
                bool needsPanel = PartInfo.NeedsOpenPanel(h.part.id);
                bool isGuide = guide.HasValue && h.part.id == guide.Value;
                bool show = hotspotsOn && !h.part.Selected && ((!needsPanel || sim.panelOpen) || isGuide);
                h.t.gameObject.SetActive(show);
                if (!show) continue;
                if (h.part.id == PartId.SidePanel) h.t.position = panel.position + Vector3.Lerp(panel.forward, Vector3.up, panelT) * 0.02f;
                h.t.rotation = viewCamera.transform.rotation;
                float size = (isGuide ? 0.075f : 0.042f) * (1f + 0.16f * Mathf.Sin(time * (isGuide ? 6f : 4f) + h.phase));
                h.t.localScale = Vector3.one * size;
            }
        }

        void BuildDesk()
        {
            deskGroup = new GameObject("DeskGroup");
            deskGroup.transform.SetParent(root, false);
            Gen.Box(deskGroup.transform, "Desk", new Vector3(-0.25f, -0.02f, 0f), new Vector3(2.4f, 0.04f, 1.1f), wood);
            Gen.Box(deskGroup.transform, "DeskPad", new Vector3(-0.2f, 0.0006f, 0.2f), new Vector3(1.0f, 0.0012f, 0.4f), Gen.Mat(Gen.Hex(0x1d2430), 0f, 0.2f));
            BuildDecor();
            var strip = Gen.Box(root, "PowerStrip", new Vector3(-0.66f, 0.012f, 0.14f), new Vector3(0.22f, 0.024f, 0.05f), white);
            strip.gameObject.AddComponent<PcPart>().id = PartId.PowerCable;
            var stripBox = strip.gameObject.AddComponent<BoxCollider>();
            stripBox.size = new Vector3(1.1f, 2.2f, 1.6f);
            Gen.Box(strip, "Switch", new Vector3(0.3f, 0.5f, 0.52f), new Vector3(0.1f, 0.12f, 0.05f), Gen.Mat(Gen.Hex(0xd7413f), 0f, 0.3f, 0.6f));
        }

        static readonly Dictionary<string, Texture2D> PegTextures = new();

        static Texture2D PegTexture(WallTheme theme)
        {
            if (PegTextures.TryGetValue(theme.name, out var cached) && cached != null) return cached;
            const int N = 256, step = 16;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = "Pegboard" + theme.name, wrapMode = TextureWrapMode.Repeat };
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x % step) - step / 2f + 0.5f, dy = (y % step) - step / 2f + 0.5f;
                    tex.SetPixel(x, y, dx * dx + dy * dy < 7f ? theme.pegHole : theme.pegBase);
                }
            tex.Apply();
            return PegTextures[theme.name] = tex;
        }

        public int wallpaper = 1;
        Transform wallpaperQuad;

        void Egg(Transform t, string key, Vector3 size)
        {
            var box = t.gameObject.AddComponent<BoxCollider>();
            box.size = size;
            t.gameObject.AddComponent<EasterEgg>().key = key;
        }

        void BuildDecor()
        {
            var d = deskGroup.transform;
            var wg = new GameObject("WallGroup").transform;
            wg.SetParent(d, false);
            wallGroup = wg.gameObject;
            // Workshop wall with a pegboard, a shelf and some props; the wall colour is the player's choice.
            var wallMat = Gen.Mat(Color.white, 0f, 0.15f, 0f, PegTexture(Unlocks.Theme));
            var wall = Gen.Box(wg, "Wall", new Vector3(-0.25f, 0.62f, -0.6f), new Vector3(3.2f, 1.25f, 0.03f), wallMat);
            wall.GetComponent<Renderer>().material.mainTextureScale = new Vector2(24f, 9f);
            Gen.Box(wg, "Baseboard", new Vector3(-0.25f, 0.025f, -0.578f), new Vector3(3.2f, 0.05f, 0.014f), Gen.Mat(Gen.Hex(0xe8dcc0), 0f, 0.3f));
            var shelf = Gen.Box(wg, "Shelf", new Vector3(0.45f, 0.62f, -0.5f), new Vector3(0.6f, 0.02f, 0.16f), wood);
            Gen.Box(shelf, "BracketL", new Vector3(-0.4f, -1.9f, 0f), new Vector3(0.03f, 1.8f, 0.5f), darkMetal);
            Gen.Box(shelf, "BracketR", new Vector3(0.4f, -1.9f, 0f), new Vector3(0.03f, 1.8f, 0.5f), darkMetal);
            var can = new[] { Gen.Hex(0xF26B1D), Gen.Hex(0xFFC23D), Gen.Hex(0x3FA66A) };
            for (int i = 0; i < 3; i++) Gen.Cyl(wg, "Can" + i, new Vector3(0.28f + i * 0.09f, 0.71f, -0.5f), 0.07f, 0.1f, Gen.Mat(can[i], 0.1f, 0.4f));
            Gen.Box(wg, "Crate", new Vector3(0.62f, 0.66f, -0.5f), new Vector3(0.1f, 0.08f, 0.12f), Gen.Mat(Gen.Hex(0xcfa56a), 0f, 0.25f));
            // Hanging wrenches on the pegboard.
            var steelMat = Gen.Mat(Gen.Hex(0xb9c1c9), 1f, 0.6f);
            for (int i = 0; i < 4; i++)
            {
                float x = -0.85f + i * 0.17f;
                Gen.Box(wg, "Wrench" + i, new Vector3(x, 0.78f - i * 0.01f, -0.58f), new Vector3(0.025f, 0.22f - i * 0.02f, 0.012f), steelMat);
                Gen.Cyl(wg, "WrenchHead" + i, new Vector3(x, 0.89f - i * 0.02f, -0.58f), 0.06f, 0.012f, steelMat, Quaternion.Euler(90, 0, 0));
            }
            // Things that arrive as the player earns stars.
            if (Unlocks.Has("lamp"))
            {
                var lamp = Gen.Mat(Gen.Hex(0xF26B1D), 0.2f, 0.4f);
                Gen.Cyl(d, "LampBase", new Vector3(0.88f, 0.01f, -0.28f), 0.12f, 0.02f, black);
                Gen.Cyl(d, "LampArm1", new Vector3(0.88f, 0.15f, -0.28f), 0.012f, 0.28f, lamp);
                Gen.Cyl(d, "LampArm2", new Vector3(0.82f, 0.29f, -0.28f), 0.012f, 0.18f, lamp, Quaternion.Euler(0, 0, 70));
                Gen.Cyl(d, "LampHead", new Vector3(0.74f, 0.27f, -0.28f), 0.09f, 0.07f, lamp, Quaternion.Euler(0, 0, 20));
            }
            if (Unlocks.Has("trophy"))
            {
                var gold = Gen.Mat(Gen.Hex(0xE6B422), 1f, 0.8f);
                Gen.Cyl(d, "TrophyBase", new Vector3(0.34f, 0.01f, -0.42f), 0.09f, 0.02f, gold);
                Gen.Cyl(d, "TrophyStem", new Vector3(0.34f, 0.05f, -0.42f), 0.014f, 0.06f, gold);
                Gen.Cyl(d, "TrophyCup", new Vector3(0.34f, 0.105f, -0.42f), 0.07f, 0.05f, gold);
            }
            if (Unlocks.Has("cube"))
            {
                var cube = Gen.Box(wg, "CompanionCube", new Vector3(0.54f, 0.665f, -0.5f), new Vector3(0.06f, 0.06f, 0.06f), Gen.Mat(Gen.Hex(0xB9BEC6), 0.2f, 0.4f));
                Gen.Box(cube, "Heart", new Vector3(0f, 0f, 0.505f), new Vector3(0.38f, 0.38f, 0.02f), Gen.Mat(Gen.Hex(0xE9788A), 0f, 0.4f, 0.4f));
                Egg(cube, "cube", Vector3.one * 1.3f);
            }
            // A small red-and-white ball that nobody mentions.
            var ball = Gen.Ball(d, "Ball", new Vector3(-0.93f, 0.0125f, -0.3f), 0.05f, Gen.Mat(Gen.Hex(0xD6403A), 0f, 0.7f));
            Gen.Cyl(ball, "Band", Vector3.zero, 1.01f, 0.1f, Gen.Mat(Gen.Hex(0xF4EBD8), 0f, 0.5f));
            Gen.Ball(ball, "Button", new Vector3(0f, 0f, 0.5f), 0.22f, Gen.Mat(Color.white, 0f, 0.5f));
            Egg(ball, "ball", Vector3.one * 1.4f);

            // Real props from Sketchfab (CC BY), see the credits.
            if (Unlocks.Has("plant")) ModelKit.Place("plant", d, new Vector3(0.75f, 0.17f, -0.36f), Quaternion.Euler(-90, 0, 0), new Vector3(0.22f, 0.34f, 0.22f));
            if (Unlocks.Has("mug")) ModelKit.Place("mug", d, new Vector3(-0.38f, 0.045f, 0.2f), Quaternion.Euler(-90, 0, 0), new Vector3(0.09f, 0.09f, 0.09f));
            if (Unlocks.Has("tools")) ModelKit.Place("tools", d, new Vector3(0.62f, 0.006f, 0.3f), Quaternion.Euler(-90, 0, 0), new Vector3(0.34f, 0.012f, 0.22f));
            ModelKit.Place("keyboard", d, new Vector3(-0.78f, 0.012f, 0.0f), Quaternion.Euler(-90, 0, 0), new Vector3(0.44f, 0.024f, 0.15f), "keyboard", true);
            BuildFigurine(d, new Vector3(0.4f, 0f, 0.08f));
            BuildToys(d);
        }

        /// <summary>Small keepsakes earned with stars; each one hides a line of text for whoever taps it.</summary>
        void BuildToys(Transform d)
        {
            Material M(int hex, float metal = 0f, float smooth = 0.4f) => Gen.Mat(Gen.Hex(hex), metal, smooth);
            if (Unlocks.Has("duck"))
            {
                var duck = new GameObject("Duck").transform;
                duck.SetParent(d, false);
                duck.localPosition = new Vector3(-0.62f, 0f, 0.22f);
                duck.localRotation = Quaternion.Euler(0, 25f, 0);
                var yellow = M(0xFFD23D, 0f, 0.7f);
                Gen.Ball(duck, "Body", new Vector3(0, 0.03f, 0), 0.06f, yellow).localScale = new Vector3(0.07f, 0.05f, 0.05f);
                Gen.Ball(duck, "Head", new Vector3(0.022f, 0.065f, 0), 0.035f, yellow);
                Gen.Box(duck, "Beak", new Vector3(0.042f, 0.062f, 0), new Vector3(0.018f, 0.007f, 0.016f), M(0xF26B1D));
                Gen.Box(duck, "Eye", new Vector3(0.032f, 0.072f, 0.014f), Vector3.one * 0.005f, black);
                Gen.Box(duck, "Tail", new Vector3(-0.034f, 0.045f, 0), new Vector3(0.014f, 0.016f, 0.02f), yellow, Quaternion.Euler(0, 0, 30));
                Egg(duck, "duck", new Vector3(0.1f, 0.09f, 0.07f));
            }
            if (Unlocks.Has("robot"))
            {
                var robot = new GameObject("Robot").transform;
                robot.SetParent(d, false);
                robot.localPosition = new Vector3(0.24f, 0f, 0.32f);
                robot.localRotation = Quaternion.Euler(0, -20f, 0);
                var tin = M(0xB9C1C9, 0.9f, 0.6f);
                Gen.Box(robot, "Body", new Vector3(0, 0.045f, 0), new Vector3(0.05f, 0.05f, 0.035f), tin);
                Gen.Box(robot, "Head", new Vector3(0, 0.088f, 0), new Vector3(0.04f, 0.032f, 0.032f), tin);
                Gen.Box(robot, "EyeL", new Vector3(-0.01f, 0.09f, 0.017f), new Vector3(0.01f, 0.008f, 0.004f), M(0xF26B1D, 0f, 0.5f));
                Gen.Box(robot, "EyeR", new Vector3(0.01f, 0.09f, 0.017f), new Vector3(0.01f, 0.008f, 0.004f), M(0xF26B1D, 0f, 0.5f));
                Gen.Cyl(robot, "Antenna", new Vector3(0, 0.113f, 0), 0.004f, 0.02f, tin);
                Gen.Ball(robot, "Tip", new Vector3(0, 0.125f, 0), 0.008f, M(0xD6403A));
                foreach (var s in new[] { -1f, 1f })
                {
                    Gen.Box(robot, "Arm", new Vector3(s * 0.033f, 0.045f, 0), new Vector3(0.01f, 0.04f, 0.012f), tin);
                    Gen.Box(robot, "Leg", new Vector3(s * 0.014f, 0.012f, 0), new Vector3(0.014f, 0.024f, 0.016f), tin);
                }
                Gen.Cyl(robot, "Key", new Vector3(0, 0.05f, -0.03f), 0.02f, 0.004f, M(0xC9A24A, 1f, 0.7f), Quaternion.Euler(90, 0, 0));
                Egg(robot, "robot", new Vector3(0.08f, 0.14f, 0.06f));
            }
            if (Unlocks.Has("floppy"))
            {
                var floppy = Gen.Box(d, "Floppy", new Vector3(-0.18f, 0.004f, 0.3f), new Vector3(0.09f, 0.008f, 0.09f), M(0x2B4C9B), Quaternion.Euler(0, 15f, 0));
                Gen.Box(floppy, "Shutter", new Vector3(0.1f, 0.6f, 0f), new Vector3(0.5f, 0.6f, 1f), M(0xB9C1C9, 1f, 0.6f));
                Gen.Box(floppy, "Label", new Vector3(0f, -0.65f, 0f), new Vector3(0.65f, 0.35f, 1f), M(0xF4EBD8));
                Egg(floppy, "floppy", new Vector3(1f, 4f, 1f));
            }
            if (Unlocks.Has("penguin"))
            {
                var tux = new GameObject("Penguin").transform;
                tux.SetParent(d, false);
                tux.localPosition = new Vector3(0.62f, 0f, -0.05f);
                tux.localRotation = Quaternion.Euler(0, -30f, 0);
                Gen.Ball(tux, "Body", new Vector3(0, 0.045f, 0), 0.07f, M(0x23272E)).localScale = new Vector3(0.06f, 0.09f, 0.055f);
                Gen.Ball(tux, "Belly", new Vector3(0, 0.04f, 0.013f), 0.05f, M(0xF4EBD8)).localScale = new Vector3(0.04f, 0.065f, 0.03f);
                Gen.Ball(tux, "Head", new Vector3(0, 0.1f, 0), 0.04f, M(0x23272E));
                Gen.Box(tux, "Beak", new Vector3(0, 0.097f, 0.02f), new Vector3(0.016f, 0.008f, 0.014f), M(0xF2A51D));
                foreach (var s in new[] { -1f, 1f })
                {
                    Gen.Box(tux, "Eye", new Vector3(s * 0.01f, 0.108f, 0.017f), Vector3.one * 0.006f, M(0xFFFFFF));
                    Gen.Box(tux, "Foot", new Vector3(s * 0.014f, 0.004f, 0.012f), new Vector3(0.018f, 0.008f, 0.03f), M(0xF2A51D));
                }
                Egg(tux, "penguin", new Vector3(0.08f, 0.13f, 0.07f));
            }
        }

        /// <summary>A small keepsake on the desk that matches the customer's wallpaper (cat, flowers, rocket, sunset, invader, hourglass, mountain).</summary>
        void BuildFigurine(Transform d, Vector3 at)
        {
            var f = new GameObject("Figurine").transform;
            f.SetParent(d, false);
            f.localPosition = at;
            Material M(int hex, float metal = 0f, float smooth = 0.4f) => Gen.Mat(Gen.Hex(hex), metal, smooth);
            Gen.Cyl(f, "Plinth", new Vector3(0, 0.01f, 0), 0.12f, 0.02f, M(0x2A2622, 0.2f));
            switch (wallpaper)
            {
                case 1:
                {
                    var fur = M(0x7C8AA0);
                    Gen.Box(f, "Body", new Vector3(0, 0.055f, 0), new Vector3(0.06f, 0.07f, 0.045f), fur);
                    Gen.Ball(f, "Head", new Vector3(0, 0.11f, 0.005f), 0.055f, fur);
                    foreach (var s in new[] { -1f, 1f })
                    {
                        Gen.Box(f, "Ear", new Vector3(s * 0.017f, 0.143f, 0.005f), new Vector3(0.016f, 0.02f, 0.012f), fur, Quaternion.Euler(0, 0, s * -15f));
                        Gen.Box(f, "Eye", new Vector3(s * 0.014f, 0.113f, 0.03f), new Vector3(0.009f, 0.012f, 0.004f), M(0xD8D43A, 0f, 0.8f));
                    }
                    Gen.Box(f, "Tail", new Vector3(0.036f, 0.05f, -0.01f), new Vector3(0.012f, 0.06f, 0.012f), fur, Quaternion.Euler(0, 0, -20f));
                    break;
                }
                case 2:
                {
                    Gen.Cyl(f, "Vase", new Vector3(0, 0.055f, 0), 0.05f, 0.07f, M(0x4A7FB5, 0.1f, 0.7f));
                    int[] colours = { 0xE9788A, 0xFFC23D, 0xF4EBD8 };
                    for (int i = 0; i < 3; i++)
                    {
                        float x = (i - 1) * 0.02f, h = 0.12f + (i == 1 ? 0.025f : 0f);
                        Gen.Cyl(f, "Stem", new Vector3(x * 0.6f, 0.11f, 0), 0.004f, 0.1f, M(0x3FA66A), Quaternion.Euler(0, 0, -x * 250f));
                        Gen.Ball(f, "Flower", new Vector3(x, h + 0.03f, 0), 0.032f, M(colours[i]));
                    }
                    break;
                }
                case 3:
                {
                    var white = M(0xF4EBD8, 0.2f, 0.6f);
                    var red = M(0xD6403A);
                    Gen.Cyl(f, "Rocket", new Vector3(0, 0.09f, 0), 0.04f, 0.12f, white);
                    Gen.Ball(f, "Nose", new Vector3(0, 0.15f, 0), 0.04f, red);
                    Gen.Ball(f, "Window", new Vector3(0, 0.105f, 0.017f), 0.016f, M(0x58B7E8, 0f, 0.9f));
                    foreach (var a in new[] { 0f, 90f, 180f, 270f })
                        Gen.Box(f, "Fin", Quaternion.Euler(0, a, 0) * new Vector3(0.026f, 0.045f, 0), new Vector3(0.006f, 0.04f, 0.02f), red, Quaternion.Euler(0, a, 0));
                    break;
                }
                case 4:
                {
                    Gen.Box(f, "Stand", new Vector3(0, 0.03f, 0), new Vector3(0.09f, 0.02f, 0.05f), M(0x3B2A63));
                    Gen.Cyl(f, "Sun", new Vector3(0, 0.085f, 0), 0.09f, 0.01f, M(0xF26B8A, 0f, 0.5f), Quaternion.Euler(90, 0, 0));
                    Gen.Cyl(f, "SunCore", new Vector3(0, 0.085f, 0.006f), 0.06f, 0.01f, M(0xFFC23D, 0f, 0.5f), Quaternion.Euler(90, 0, 0));
                    break;
                }
                case 5:
                {
                    string[] rows = { "..X.X..", ".XXXXX.", "XX.X.XX", "XXXXXXX", "X.X.X.X" };
                    var green = M(0x57D26B, 0f, 0.5f);
                    for (int r = 0; r < rows.Length; r++)
                        for (int c = 0; c < 7; c++)
                            if (rows[r][c] == 'X')
                                Gen.Box(f, "Pixel", new Vector3((c - 3) * 0.015f, 0.04f + (rows.Length - 1 - r) * 0.015f, 0), Vector3.one * 0.014f, green);
                    break;
                }
                case 6:
                {
                    var brass = M(0xC9A24A, 1f, 0.7f);
                    Gen.Cyl(f, "Bottom", new Vector3(0, 0.025f, 0), 0.07f, 0.01f, brass);
                    Gen.Cyl(f, "Top", new Vector3(0, 0.135f, 0), 0.07f, 0.01f, brass);
                    foreach (var s in new[] { -1f, 1f })
                        Gen.Cyl(f, "Post", new Vector3(s * 0.03f, 0.08f, 0), 0.006f, 0.11f, brass);
                    var sand = M(0xFFC23D, 0f, 0.8f);
                    Gen.Ball(f, "BulbTop", new Vector3(0, 0.1f, 0), 0.045f, sand);
                    Gen.Ball(f, "BulbBottom", new Vector3(0, 0.055f, 0), 0.045f, sand);
                    break;
                }
                default:
                {
                    var rock = M(0x7B8794);
                    Gen.Box(f, "Hill1", new Vector3(0, 0.04f, 0), new Vector3(0.09f, 0.04f, 0.06f), rock);
                    Gen.Box(f, "Hill2", new Vector3(0, 0.075f, 0), new Vector3(0.06f, 0.04f, 0.045f), rock);
                    Gen.Box(f, "Peak", new Vector3(0, 0.108f, 0), new Vector3(0.035f, 0.03f, 0.03f), M(0xF4EBD8));
                    break;
                }
            }
        }

        void BuildCase()
        {
            const float D = 0.44f, H = 0.46f, W = 0.205f, T = 0.012f;
            var chassis = Part(PartId.Chassis, root, "Chassis", Vector3.zero);
            var t = chassis.transform;
            // Walls abut instead of overlapping, so no two faces share a plane and nothing flickers.
            Gen.Box(t, "Floor", new Vector3(0, T / 2f, 0), new Vector3(D - 2f * T, T, W), shell);
            Gen.Box(t, "Top", new Vector3(0, H - T / 2f, 0), new Vector3(D - 2f * T, T, W), shell);
            Gen.Box(t, "BackWall", new Vector3(0, H / 2f, -W / 2f + 0.003f), new Vector3(D - 2f * T, H - 2f * T, 0.004f), Gen.Mat(Gen.Hex(0x59616b), 0.4f, 0.4f));
            var grill = Gen.Mat(Color.white, 0f, 0.4f, 0f, Gen.Grill(256, Gen.Hex(0xa5adb6), Gen.Hex(0x2f343b)));
            Gen.Box(t, "Front", new Vector3(D / 2f - T / 2f, H / 2f, 0), new Vector3(T, H, W), grill);
            Gen.Box(t, "Rear", new Vector3(-D / 2f + T / 2f, H / 2f, 0), new Vector3(T, H, W), shell);
            Gen.Box(t, "FrontStripe", new Vector3(D / 2f + 0.0004f, H * 0.1f, 0), new Vector3(0.0008f, 0.01f, W - 0.04f), Gen.Mat(Gen.Hex(0xF26B1D), 0f, 0.3f, 0.5f));
            var slot = Gen.Mat(Gen.Hex(0x2a2e34), 0.2f, 0.3f);
            for (int i = 0; i < 6; i++)
                Gen.Box(t, "Vent" + i, new Vector3(-0.1f + i * 0.04f, H + 0.0004f, 0), new Vector3(0.026f, 0.0008f, W - 0.08f), slot);
            foreach (var fx in new[] { -0.17f, 0.17f })
                foreach (var fz in new[] { -0.07f, 0.07f })
                    Gen.Box(t, "Foot", new Vector3(fx, -0.004f, fz), new Vector3(0.04f, 0.008f, 0.03f), rubber);
            // The colliders of the frame: the glass side is its own part.
            Col(t, new Vector3(0, H - T / 2f, 0), new Vector3(D, 0.02f, W));
            Col(t, new Vector3(0, T / 2f, 0), new Vector3(D, 0.02f, W));
            Col(t, new Vector3(D / 2f - T / 2f, H / 2f, 0), new Vector3(0.02f, H, W));
            Col(t, new Vector3(-D / 2f + T / 2f, H / 2f, 0), new Vector3(0.02f, H, W));
            Gen.Label(t, "TALLER", 0.012f, Gen.Hex(0xF26B1D), new Vector3(D / 2f + 0.0012f, H - 0.04f, 0.0f), Quaternion.Euler(0, -90, 0));

            var glass = Part(PartId.SidePanel, root, "SidePanel", new Vector3(0, H / 2f, W / 2f + 0.002f));
            panel = glass.transform;
            float pw = D - 0.012f, ph = H - 0.012f, bw = 0.014f;
            Gen.Box(panel, "Glass", Vector3.zero, new Vector3(pw - 2f * bw, ph - 2f * bw, 0.003f), Gen.Glass(new Color(0.55f, 0.75f, 0.85f, 0.05f), 0.55f));
            var edge = Gen.Mat(Gen.Hex(0x2a2f36), 0.6f, 0.45f);
            Gen.Box(panel, "EdgeTop", new Vector3(0, ph / 2f - bw / 2f, 0), new Vector3(pw, bw, 0.006f), edge);
            Gen.Box(panel, "EdgeBottom", new Vector3(0, -ph / 2f + bw / 2f, 0), new Vector3(pw, bw, 0.006f), edge);
            Gen.Box(panel, "EdgeLeft", new Vector3(-pw / 2f + bw / 2f, 0, 0), new Vector3(bw, ph - 2f * bw, 0.006f), edge);
            Gen.Box(panel, "EdgeRight", new Vector3(pw / 2f - bw / 2f, 0, 0), new Vector3(bw, ph - 2f * bw, 0.006f), edge);
            foreach (var sx in new[] { -1f, 1f })
                foreach (var sy in new[] { -1f, 1f })
                    Gen.Cyl(panel, "Screw", new Vector3(sx * (pw / 2f - bw / 2f), sy * (ph / 2f - bw / 2f), 0.0035f), 0.008f, 0.002f, steel, Quaternion.Euler(90, 0, 0));
            panelCollider = Col(panel, Vector3.zero, new Vector3(pw, ph, 0.014f));
            // an orange grip: pull it to take the panel off, or carry the panel by it back to the case
            var grip = Gen.Box(panel, "Grip", new Vector3(pw / 2f - 0.08f, ph / 2f - bw / 2f, 0.009f), new Vector3(0.07f, 0.016f, 0.012f), Gen.Mat(Gen.Hex(0xF26B1D), 0f, 0.4f, 0.25f));
            Col(grip, Vector3.zero, new Vector3(2.2f, 4f, 4f));
            grip.gameObject.AddComponent<DragHandle>().kind = DragKind.Panel;
        }

        void BuildBoard()
        {
            var mb = Part(PartId.Motherboard, root, "Motherboard", new Vector3(-0.0375f, 0.215f, -0.0875f));
            var t = mb.transform;
            Gen.Box(t, "Pcb", Vector3.zero, new Vector3(0.305f, 0.244f, 0.003f), board);
            Col(t, new Vector3(0, 0, 0.01f), new Vector3(0.305f, 0.244f, 0.03f));
            // Everything below is positioned in case space, so keep it under the board but offset back.
            Vector3 L(float x, float y, float z) => new Vector3(x + 0.0375f, y - 0.215f, z + 0.0875f);
            Gen.Box(t, "Socket", L(-0.07f, 0.268f, -0.0845f), new Vector3(0.048f, 0.048f, 0.004f), Gen.Mat(Gen.Hex(0x30343c), 0.6f, 0.5f));
            Gen.Box(t, "Cpu", L(-0.07f, 0.268f, -0.0815f), new Vector3(0.037f, 0.037f, 0.0025f), alu);
            Gen.Box(t, "VrmLeft", L(-0.125f, 0.28f, -0.078f), new Vector3(0.018f, 0.09f, 0.016f), darkMetal);
            Gen.Box(t, "VrmTop", L(-0.07f, 0.35f, -0.078f), new Vector3(0.09f, 0.016f, 0.016f), darkMetal);
            Gen.Box(t, "Chipset", L(0.05f, 0.125f, -0.08f), new Vector3(0.05f, 0.05f, 0.012f), Gen.Mat(Gen.Hex(0x303640), 0.8f, 0.5f));
            Gen.Label(t, "B550", 0.01f, Gen.Hex(0xF26B1D), L(0.05f, 0.125f, -0.0735f));
            for (int i = 0; i < 3; i++)
                Gen.Box(t, "Pcie" + i, L(-0.045f, 0.098f + i * 0.045f, -0.0835f), new Vector3(0.16f, 0.006f, 0.005f), black);
            Gen.Box(t, "Atx24", L(0.108f, 0.2f, -0.081f), new Vector3(0.008f, 0.05f, 0.012f), white);
            for (int i = 0; i < 4; i++)
                Gen.Box(t, "Sata" + i, L(0.1f, 0.28f + i * 0.0085f, -0.0835f), new Vector3(0.016f, 0.006f, 0.006f), black);
            Gen.Cyl(t, "Speaker", L(0.01f, 0.115f, -0.0835f), 0.008f, 0.004f, gold, Quaternion.Euler(90, 0, 0));
            // The motherboard's own video port on the rear panel.
            Gen.Box(root, "BoardIo", new Vector3(-0.2185f, 0.29f, -0.07f), new Vector3(0.006f, 0.05f, 0.045f), Gen.Mat(Gen.Hex(0x20242b), 0.8f, 0.5f));
            Gen.Box(root, "BoardHdmi", new Vector3(-0.2222f, 0.29f, -0.07f), new Vector3(0.002f, 0.007f, 0.016f), black);
        }

        void BuildPsu()
        {
            var psu = Part(PartId.Psu, root, "Psu", new Vector3(-0.095f, 0.044f, 0f));
            var t = psu.transform;
            Gen.Box(t, "Shroud", Vector3.zero, new Vector3(0.19f, 0.088f, 0.19f), Gen.Mat(Gen.Hex(0x1b1d23), 0.7f, 0.55f));
            Gen.Box(t, "ShroudStripe", new Vector3(0, 0.03f, 0.0955f), new Vector3(0.19f, 0.004f, 0.0016f), Gen.Mat(Gen.Hex(0xF26B1D), 0f, 0.3f, 0.7f));
            Gen.Label(t, "9001W", 0.014f, Gen.Hex(0x8b96a3), new Vector3(0.05f, -0.025f, 0.0962f));
            Col(t, Vector3.zero, new Vector3(0.19f, 0.088f, 0.19f));

            var fanPart = Part(PartId.PsuFan, t, "PsuFan", new Vector3(-0.04f, 0.0f, 0.0955f));
            var ft = fanPart.transform;
            Gen.Cyl(ft, "Grill", Vector3.zero, 0.07f, 0.002f, Gen.Mat(Color.white, 0f, 0.4f, 0f, Gen.Grill(128, Gen.Hex(0x2a2d34), Gen.Hex(0x050506))), Quaternion.Euler(90, 0, 0));
            var dust = Gen.Cyl(ft, "Dust", new Vector3(0, 0, 0.0016f), 0.068f, 0.0005f, Gen.Alpha(dustTexture), Quaternion.Euler(90, 0, 0));
            Gen.NoHighlight(dust);
            var rig = new FanRig { dust = () => sim.dustPsu, spins = () => false, dustRenderer = dust.GetComponent<Renderer>(), part = PartId.PsuFan };
            fans.Add(rig);
            Col(ft, Vector3.zero, new Vector3(0.075f, 0.075f, 0.02f));

            // Rear connections.
            Gen.Box(root, "PsuInlet", new Vector3(-0.2225f, 0.06f, 0f), new Vector3(0.006f, 0.03f, 0.04f), Gen.Mat(Gen.Hex(0x20242b), 0.7f, 0.5f));
            var sw = Part(PartId.PsuSwitch, root, "PsuSwitch", new Vector3(-0.2235f, 0.022f, 0.055f));
            Gen.Box(sw.transform, "Plate", Vector3.zero, new Vector3(0.004f, 0.026f, 0.018f), black);
            rocker = Gen.Box(sw.transform, "Rocker", new Vector3(-0.0022f, 0, 0), new Vector3(0.004f, 0.016f, 0.011f), Gen.Mat(Gen.Hex(0xe14b4b), 0f, 0.3f, 0.5f));
            Col(sw.transform, Vector3.zero, new Vector3(0.08f, 0.09f, 0.1f));
        }

        void BuildCooler()
        {
            var cooler = Part(PartId.CpuCooler, root, "CpuCooler", new Vector3(-0.07f, 0.268f, 0f));
            coolerBody = cooler.transform;
            var t = coolerBody;
            var tower = ModelKit.Place("cooler", t, new Vector3(0, 0, -0.045f), CoolerOrientation, new Vector3(0.12f, 0.125f, 0.075f), "Heatsink", true,
                "spin_cooler", "spin_cooler.001", "coolerfan_base");
            if (tower == null)
            {
                var fins = Gen.Mat(Color.white, 1f, 0.5f, 0f, Gen.Grill(256, Gen.Hex(0xb5bcc4), Gen.Hex(0x3b4047)));
                Gen.Box(t, "Fins", new Vector3(0, 0, -0.045f), new Vector3(0.085f, 0.125f, 0.07f), fins);
                for (int i = 0; i < 4; i++)
                    Gen.Cyl(t, "Pipe" + i, new Vector3(-0.03f + i * 0.02f, 0.066f, -0.075f), 0.007f, 0.012f, copper);
                Gen.Box(t, "Cap", new Vector3(0, 0.0645f, -0.045f), new Vector3(0.087f, 0.003f, 0.072f), darkMetal);
            }
            Col(t, new Vector3(0, 0, -0.045f), new Vector3(0.09f, 0.13f, 0.075f));

            var fanPart = Part(PartId.CpuFan, t, "CpuFan", new Vector3(0, 0, 0.0025f));
            var rig = BuildFan(fanPart.transform, "Fan", Vector3.zero, Quaternion.identity, 0.12f, true,
                () => sim.dustCpu, () => sim.cpuFanConnected && sim.running, 1300f);
            _ = rig;
            Col(fanPart.transform, Vector3.zero, new Vector3(0.12f, 0.12f, 0.03f));

            var hdr = Part(PartId.CpuFanHeader, root, "CpuFanHeader", new Vector3(-0.07f, 0.34f, -0.083f));
            Gen.Box(hdr.transform, "Header", Vector3.zero, new Vector3(0.022f, 0.008f, 0.007f), white);
            Col(hdr.transform, Vector3.zero, new Vector3(0.04f, 0.03f, 0.03f));

            // Thermal paste on the CPU, visible only when the cooler is off.
            paste = Gen.Cyl(root, "Paste", new Vector3(-0.07f, 0.268f, -0.0793f), 0.03f, 0.0016f, Gen.Mat(Gen.Hex(0xa79a82), 0f, 0.25f), Quaternion.Euler(90, 0, 0));
            pasteRenderer = paste.GetComponent<Renderer>();
            Gen.NoHighlight(paste);
        }

        public static Quaternion CoolerOrientation = Quaternion.Euler(0, -90, 0);

        void BuildRam()
        {
            for (int i = 0; i < 4; i++)
            {
                float x = 0.015f + i * 0.0095f;
                var part = Part((PartId)((int)PartId.Ram1 + i), root, "Ram" + (i + 1), new Vector3(x, 0.265f, -0.083f));
                var t = part.transform;
                Gen.Box(t, "Slot", Vector3.zero, new Vector3(0.0072f, 0.133f, 0.012f), black);
                slotKey[i] = Gen.Box(t, "Key", new Vector3(0, -0.02f, 0.0066f), new Vector3(0.0048f, 0.004f, 0.002f), Gen.Mat(Gen.Hex(0xf2c230), 0f, 0.3f, 0.6f));
                Gen.NoHighlight(slotKey[i]);
                clipTop[i] = Gen.Box(t, "ClipTop", new Vector3(0, 0.0685f, 0.002f), new Vector3(0.0066f, 0.01f, 0.008f), white);
                clipBottom[i] = Gen.Box(t, "ClipBottom", new Vector3(0, -0.0685f, 0.002f), new Vector3(0.0066f, 0.01f, 0.008f), white);
                stick[i] = BuildStick(t, new Vector3(0, 0, 0.023f), i);
                Col(t, new Vector3(0, 0, 0.018f), new Vector3(0.0098f, 0.14f, 0.05f));
            }
            handStick = BuildStick(root, Vector3.zero, 9);
            var handBox = handStick.gameObject.AddComponent<BoxCollider>();
            handBox.size = new Vector3(0.05f, 0.14f, 0.06f);
            handStick.gameObject.AddComponent<DragHandle>().kind = DragKind.HandRam;
            handNotch = Gen.Box(handStick, "Notch", new Vector3(0, -0.02f, -0.0155f), new Vector3(0.0048f, 0.004f, 0.003f), Gen.Mat(Gen.Hex(0xf2c230), 0f, 0.3f, 0.8f));
            Gen.NoHighlight(handNotch);
            handStick.gameObject.SetActive(false);
        }

        Transform BuildStick(Transform parent, Vector3 pos, int index)
        {
            var s = new GameObject("Stick" + index).transform;
            s.SetParent(parent, false);
            s.localPosition = pos;
            if (ModelKit.Place("ram", s, Vector3.zero, Quaternion.Euler(0, 90, 0), new Vector3(0.0075f, 0.133f, 0.034f), "Model") != null) return s;
            Gen.Box(s, "Pcb", Vector3.zero, new Vector3(0.0016f, 0.131f, 0.034f), ramPcb);
            Gen.Box(s, "Pins", new Vector3(0, -0.0645f, 0), new Vector3(0.0018f, 0.004f, 0.032f), gold);
            var sp = Gen.Mat(Gen.Hex(0x3a3f48), 0.9f, 0.5f);
            Gen.Box(s, "SpreaderA", new Vector3(0.0022f, 0.006f, 0.001f), new Vector3(0.0024f, 0.112f, 0.03f), sp);
            Gen.Box(s, "SpreaderB", new Vector3(-0.0022f, 0.006f, 0.001f), new Vector3(0.0024f, 0.112f, 0.03f), sp);
            LedBox(s, new Vector3(0, 0.0645f, 0.001f), new Vector3(0.0046f, 0.003f, 0.028f));
            return s;
        }

        void BuildGpu()
        {
            var gpu = Part(PartId.Gpu, root, "Gpu", new Vector3(-0.05f, 0.145f, -0.04f));
            gpuBody = gpu.transform;
            var t = gpuBody;
            Gen.Box(t, "Shroud", Vector3.zero, new Vector3(0.28f, 0.11f, 0.045f), Gen.Mat(Gen.Hex(0x1a1c21), 0.7f, 0.5f));
            Gen.Box(t, "Backplate", new Vector3(0, 0, -0.0235f), new Vector3(0.28f, 0.108f, 0.002f), darkMetal);
            LedBox(t, new Vector3(0, 0.056f, 0f), new Vector3(0.27f, 0.003f, 0.03f));
            Gen.Label(t, "TALLER GPU", 0.011f, Gen.Hex(0x8b96a3), new Vector3(0, -0.046f, 0.0232f));
            Gen.Box(t, "Bracket", new Vector3(-0.1475f, 0, 0f), new Vector3(0.004f, 0.12f, 0.02f), steel);
            for (int i = 0; i < 2; i++)
            {
                float x = -0.07f + i * 0.14f;
                BuildFan(t, "GpuFan" + i, new Vector3(x, 0, 0.0105f), Quaternion.identity, 0.095f, true,
                    () => sim.dustGpu, () => sim.running, 1100f, false);
            }
            Col(t, Vector3.zero, new Vector3(0.28f, 0.115f, 0.05f));
            // GPU video ports on the rear bracket.
            Gen.Box(root, "GpuIo", new Vector3(-0.2215f, 0.145f, -0.045f), new Vector3(0.004f, 0.11f, 0.02f), steel);
            Gen.Box(root, "GpuHdmi", new Vector3(-0.2236f, 0.145f, -0.045f), new Vector3(0.002f, 0.007f, 0.015f), black);
            Gen.Box(root, "GpuDp", new Vector3(-0.2236f, 0.118f, -0.045f), new Vector3(0.002f, 0.007f, 0.015f), black);
        }

        void BuildFans()
        {
            var front = Part(PartId.FanFront, root, "FanFront", new Vector3(0.1925f, 0.23f, 0f));
            for (int i = 0; i < 2; i++)
                BuildFan(front.transform, "Fan" + i, new Vector3(0, -0.075f + i * 0.15f, 0f), Quaternion.Euler(0, 90, 0), 0.12f, true,
                    () => sim.dustFront, () => sim.running, 900f);
            Col(front.transform, Vector3.zero, new Vector3(0.03f, 0.3f, 0.13f));

            var rear = Part(PartId.FanRear, root, "FanRear", new Vector3(-0.2f, 0.33f, 0f));
            BuildFan(rear.transform, "Fan", Vector3.zero, Quaternion.Euler(0, -90, 0), 0.12f, true,
                () => sim.dustRear, () => sim.running, 1000f);
            Col(rear.transform, Vector3.zero, new Vector3(0.03f, 0.13f, 0.13f));
        }

        void BuildFront()
        {
            var btn = Part(PartId.PowerButton, root, "PowerButton", new Vector3(0.2245f, 0.43f, 0f));
            Gen.Cyl(btn.transform, "Ring", Vector3.zero, 0.022f, 0.004f, steel, Quaternion.Euler(0, 0, 90));
            Gen.Cyl(btn.transform, "Button", new Vector3(0.0022f, 0, 0), 0.015f, 0.004f, darkMetal, Quaternion.Euler(0, 0, 90));
            powerLed = Gen.Cyl(btn.transform, "Led", new Vector3(0.0044f, 0, 0), 0.007f, 0.002f, Gen.Mat(Color.white, 0f, 0.2f, 1f), Quaternion.Euler(0, 0, 90));
            Gen.NoHighlight(powerLed);
            Col(btn.transform, new Vector3(0.002f, 0, 0), new Vector3(0.03f, 0.04f, 0.04f));
            Gen.Box(root, "UsbA", new Vector3(0.2245f, 0.415f, 0.045f), new Vector3(0.004f, 0.006f, 0.012f), black);
            Gen.Box(root, "UsbB", new Vector3(0.2245f, 0.415f, 0.065f), new Vector3(0.004f, 0.006f, 0.012f), black);
        }

        void BuildCables()
        {
            // Wall power cable: PSU inlet to the power strip. Its plug is the tappable end.
            var plug = Part(PartId.PowerCable, root, "PowerPlug", new Vector3(-0.6f, 0.012f, 0.14f));
            plugT = plug.transform;
            plug.gameObject.AddComponent<DragHandle>().kind = DragKind.Plug;
            Gen.Box(plug.transform, "Plug", Vector3.zero, new Vector3(0.05f, 0.03f, 0.034f), black);
            Gen.Box(plug.transform, "PlugTag", new Vector3(0, 0.0165f, 0), new Vector3(0.03f, 0.004f, 0.028f), Gen.Mat(Gen.Hex(0xF26B1D), 0f, 0.3f, 0.4f));
            Col(plug.transform, Vector3.zero, new Vector3(0.12f, 0.09f, 0.1f));
            var inlet = new GameObject("PowerInletTouch");
            inlet.transform.SetParent(root, false);
            inlet.transform.localPosition = new Vector3(-0.255f, 0.05f, -0.02f);
            inlet.AddComponent<PcPart>().id = PartId.PowerCable;
            Col(inlet.transform, Vector3.zero, new Vector3(0.05f, 0.07f, 0.05f));
            powerRig = Cable("PowerCable", rubber, 0.0035f,
                new[] { new Vector3(-0.2255f, 0.06f, 0f), new Vector3(-0.27f, 0.02f, 0.0f), new Vector3(-0.38f, 0.008f, 0.06f), new Vector3(-0.5f, 0.012f, 0.12f) },
                new Vector3(-0.6f, 0.012f, 0.14f), new Vector3(-0.46f, 0.012f, 0.33f), plug.transform,
                () => sim.wallPlugged ? 1f : 0f, 0.05f, PartId.PowerCable);

            // Video cable: plug on the GPU port or on the motherboard port, other end behind the monitor.
            var vplug = Part(PartId.VideoCable, root, "VideoPlug", new Vector3(-0.234f, 0.145f, -0.045f));
            Gen.Box(vplug.transform, "Plug", Vector3.zero, new Vector3(0.018f, 0.012f, 0.02f), black);
            Col(vplug.transform, Vector3.zero, new Vector3(0.05f, 0.05f, 0.05f));
            Cable("VideoCable", rubber, 0.0028f,
                new[] { new Vector3(-0.66f, 0.2f, -0.2f), new Vector3(-0.5f, 0.1f, -0.2f), new Vector3(-0.36f, 0.12f, -0.12f) },
                new Vector3(-0.234f, 0.145f, -0.045f), new Vector3(-0.234f, 0.29f, -0.07f), vplug.transform,
                () => sim.video == VideoPort.Gpu ? 1f : 0f, 0.0f, PartId.VideoCable);

            // Front-panel cable: from the front of the case to the FRONT PANEL header on the board.
            var fh = Part(PartId.FrontHeader, root, "FrontHeader", new Vector3(0.1025f, 0.15f, -0.082f));
            Gen.Box(fh.transform, "Socket", Vector3.zero, new Vector3(0.026f, 0.012f, 0.006f), black);
            var conn = new GameObject("Connector").transform;
            conn.SetParent(root, false);
            Gen.Box(conn, "Block", Vector3.zero, new Vector3(0.024f, 0.011f, 0.008f), Gen.Mat(Gen.Hex(0xd6d9de), 0f, 0.4f));
            for (int i = 0; i < 4; i++)
                Gen.Box(conn, "Wire" + i, new Vector3(-0.009f + i * 0.006f, -0.007f, 0), new Vector3(0.002f, 0.006f, 0.002f), Gen.Mat(Led(i * 0.25f, 0.9f), 0f, 0.3f));
            Col(fh.transform, new Vector3(0, 0, 0.004f), new Vector3(0.045f, 0.03f, 0.04f));
            Cable("FrontCable", Gen.Mat(Gen.Hex(0x2b2f37), 0f, 0.3f), 0.0045f,
                new[] { new Vector3(0.208f, 0.06f, -0.07f), new Vector3(0.17f, 0.09f, -0.078f), new Vector3(0.125f, 0.12f, -0.08f) },
                new Vector3(0.1025f, 0.15f, -0.0775f), new Vector3(0.16f, 0.2f, -0.02f), conn,
                () => sim.frontHeaderOn ? 1f : 0f, 0.015f, PartId.FrontHeader);

            // CPU fan cable.
            var fconn = new GameObject("FanConnector").transform;
            fconn.SetParent(root, false);
            Gen.Box(fconn, "Block", Vector3.zero, new Vector3(0.02f, 0.007f, 0.007f), Gen.Mat(Gen.Hex(0x23252b), 0f, 0.4f));
            cpuFanCableRig = Cable("CpuFanCable", Gen.Mat(Gen.Hex(0x1b1d22), 0f, 0.3f), 0.0025f,
                new[] { new Vector3(-0.07f, 0.327f, 0.0f), new Vector3(-0.07f, 0.334f, -0.03f) },
                new Vector3(-0.07f, 0.34f, -0.0795f), new Vector3(-0.03f, 0.3f, -0.02f), fconn,
                () => sim.cpuFanConnected ? 1f : 0f, 0.02f, PartId.CpuFanHeader);

            // Decorative: 24-pin and GPU power cables.
            var sleeve = Gen.Mat(Gen.Hex(0x15171c), 0f, 0.25f);
            Cable("Atx24", sleeve, 0.009f, new[] { new Vector3(0.0f, 0.075f, -0.07f), new Vector3(0.09f, 0.09f, -0.078f), new Vector3(0.128f, 0.15f, -0.08f) },
                new Vector3(0.108f, 0.2f, -0.078f), new Vector3(0.108f, 0.2f, -0.078f), null, () => 1f, 0f);
        }

        Transform MakeDisk(Transform parent, string name)
        {
            var disk = new GameObject(name).transform;
            disk.SetParent(parent, false);
            Gen.Box(disk, "Body", Vector3.zero, new Vector3(0.1f, 0.07f, 0.007f), Gen.Mat(Gen.Hex(0x9aa3ad), 1f, 0.55f));
            Gen.Box(disk, "Label", new Vector3(0, 0, 0.0039f), new Vector3(0.082f, 0.05f, 0.0008f), Gen.Mat(Gen.Hex(0xF4EBD8), 0f, 0.35f));
            Gen.Box(disk, "Stripe", new Vector3(0, -0.018f, 0.0044f), new Vector3(0.082f, 0.008f, 0.0006f), Gen.Mat(Gen.Hex(0xF26B1D), 0f, 0.3f, 0.3f));
            Gen.Label(disk, "SSD 1 TB", 0.012f, Gen.Hex(0x1E1B18), new Vector3(0, 0.008f, 0.0046f));
            return disk;
        }

        void BuildDisk()
        {
            diskSlide = 0f;
            var bay = Part(PartId.DiskBay, root, "DiskBay", new Vector3(0.12f, 0.05f, 0f));
            var t = bay.transform;
            var metal = Gen.Mat(Gen.Hex(0x3a3f48), 0.8f, 0.5f);
            Gen.Box(t, "Tray", new Vector3(0, -0.038f, 0), new Vector3(0.12f, 0.004f, 0.15f), metal);
            Gen.Box(t, "RailL", new Vector3(-0.058f, 0, 0), new Vector3(0.004f, 0.08f, 0.15f), metal);
            Gen.Box(t, "RailR", new Vector3(0.058f, 0, 0), new Vector3(0.004f, 0.08f, 0.15f), metal);
            Gen.Box(t, "BackPlate", new Vector3(0, 0, -0.073f), new Vector3(0.12f, 0.08f, 0.004f), metal);
            Col(t, Vector3.zero, new Vector3(0.13f, 0.09f, 0.17f));

            diskMounted = MakeDisk(t, "Disk");
            diskScrews = new GameObject("Screws");
            diskScrews.transform.SetParent(diskMounted, false);
            foreach (var sx in new[] { -1f, 1f })
                foreach (var sy in new[] { -1f, 1f })
                    Gen.Cyl(diskScrews.transform, "Screw", new Vector3(sx * 0.044f, sy * 0.027f, 0.0046f), 0.008f, 0.003f, steel, Quaternion.Euler(90, 0, 0));
            diskHand = MakeDisk(root, "HandDisk");
            var diskBox = diskHand.gameObject.AddComponent<BoxCollider>();
            diskBox.size = new Vector3(0.11f, 0.08f, 0.03f);
            diskHand.gameObject.AddComponent<DragHandle>().kind = DragKind.HandDisk;

            var conn = new GameObject("DiskConnector").transform;
            conn.SetParent(root, false);
            Gen.Box(conn, "Block", Vector3.zero, new Vector3(0.016f, 0.01f, 0.01f), Gen.Mat(Gen.Hex(0xd6403a), 0f, 0.35f));
            diskCable = Cable("DiskCable", Gen.Mat(Gen.Hex(0xd6403a), 0f, 0.3f), 0.003f,
                new[] { new Vector3(0.1f, 0.28f, -0.078f), new Vector3(0.125f, 0.25f, -0.06f), new Vector3(0.15f, 0.14f, -0.04f), new Vector3(0.16f, 0.07f, -0.03f) },
                new Vector3(0.082f, 0.078f, -0.02f), new Vector3(0.17f, 0.15f, 0.12f), conn,
                () => sim.diskConnected ? 1f : 0f, 0.02f, PartId.DiskBay);
        }

        void BuildMonitor()
        {
            var mon = Part(PartId.Monitor, root, "Monitor", new Vector3(-0.72f, 0.0f, -0.2f));
            var t = mon.transform;
            Gen.Box(t, "Base", new Vector3(0, 0.006f, 0), new Vector3(0.2f, 0.012f, 0.14f), darkMetal);
            Gen.Box(t, "Neck", new Vector3(0, 0.1f, -0.01f), new Vector3(0.04f, 0.2f, 0.02f), darkMetal);
            Gen.Box(t, "Bezel", new Vector3(0, 0.3f, 0), new Vector3(0.56f, 0.32f, 0.024f), Gen.Mat(Gen.Hex(0x101216), 0.4f, 0.4f));
            var screen = Gen.Box(t, "Screen", new Vector3(0, 0.3f, 0.0125f), new Vector3(0.54f, 0.30f, 0.0008f), Gen.Mat(Color.white, 0f, 0.7f, 1f));
            Gen.NoHighlight(screen);
            screenRenderer = screen.GetComponent<Renderer>();
            var picture = Wallpapers.For(Wallpapers.Active(wallpaper));
            var pictureMat = Gen.Mat(Color.white, 0f, 0.4f, 0f, picture);
            pictureMat.SetTexture("_EmissionMap", picture);
            pictureMat.SetColor("_EmissionColor", Color.white * 1.1f);
            wallpaperQuad = Gen.Box(t, "Wallpaper", new Vector3(0, 0.3f, 0.0132f), new Vector3(0.54f, 0.30f, 0.0004f), pictureMat);
            Gen.NoHighlight(wallpaperQuad);
            wallpaperQuad.gameObject.SetActive(false);
            Col(t, new Vector3(0, 0.3f, 0), new Vector3(0.58f, 0.34f, 0.05f));
            screenTitle = Gen.Label(t, "", 0.05f, Color.white, new Vector3(0, 0.34f, 0.0135f));
            screenBody = Gen.Label(t, "", 0.028f, Color.white, new Vector3(0, 0.28f, 0.0135f));
            screenSmall = Gen.Label(t, "", 0.02f, new Color(1, 1, 1, 0.75f), new Vector3(0, 0.22f, 0.0135f));
        }

        // ---- effects ----

        /// <summary>Where a floating name tag for the part should point, or false when the part cannot be seen from the camera's side now.</summary>
        public bool LabelPoint(PartId id, Vector3 cameraWorld, out Vector3 world)
        {
            world = default;
            if (sim == null || id == PartId.Chassis || !anchors.ContainsKey(id)) return false;
            if (PartInfo.NeedsOpenPanel(id) && !sim.panelOpen) return false;
            var cam = root.InverseTransformPoint(cameraWorld);
            bool visible = id switch
            {
                PartId.PowerButton or PartId.FanFront => cam.x > 0.05f,
                PartId.PsuSwitch or PartId.PowerCable or PartId.VideoCable or PartId.FanRear => cam.x < -0.05f,
                PartId.Monitor => true,
                _ => cam.z > -0.05f,
            };
            if (!visible) return false;
            world = id == PartId.SidePanel ? panel.position : root.TransformPoint(anchors[id]);
            return true;
        }

        public Vector3 WorldAnchor(PartId id) => root.TransformPoint(AnchorOf(id));

        Vector3 AnchorOf(PartId id) => anchors.TryGetValue(id, out var at) ? at : new Vector3(0f, 0.25f, 0f);

        public void Spark(PartId id) => fx.Spark(AnchorOf(id));

        public void Dust(PartId id) => fx.Puff(AnchorOf(id), 14);

        public void PuffAtWorld(Vector3 world) => fx.Puff(root.InverseTransformPoint(world), 3);

        // ---- carrying things with a finger ----

        public bool CanDrag(DragKind kind) => kind switch
        {
            DragKind.Plug => true,
            DragKind.Panel => true,
            DragKind.HandRam => sim != null && sim.handRamGb > 0,
            DragKind.HandDisk => sim != null && sim.handDisk,
            _ => false,
        };

        /// <summary>World position of the thing being carried, used to set the plane it slides on.</summary>
        public Vector3 DragAnchor(DragKind kind) => kind switch
        {
            DragKind.Plug => plugT.position,
            DragKind.Panel => panel.position,
            DragKind.HandRam => handStick.position,
            _ => diskHand.position,
        };

        public bool DragOnFloorPlane(DragKind kind) => kind == DragKind.Plug;

        public void DragMove(DragKind kind, Vector3 world)
        {
            var l = root.InverseTransformPoint(world);
            switch (kind)
            {
                case DragKind.Plug: powerRig.drag = new Vector3(l.x, Mathf.Max(0.02f, l.y), l.z); break;
                case DragKind.Panel: panelDrag = l; break;
                case DragKind.HandRam: ramDrag = l; break;
                case DragKind.HandDisk: diskDrag = l; break;
            }
        }

        /// <summary>Lets go: returns the action the drop means (plug in, take the panel off, press the RAM in...), or nothing to snap back.</summary>
        public (ActionId action, PartId part)? DragEnd(DragKind kind, Vector3 world)
        {
            var l = root.InverseTransformPoint(world);
            (ActionId, PartId)? result = null;
            switch (kind)
            {
                case DragKind.Plug:
                {
                    float away = Vector3.Distance(l, powerRig.plugged);
                    if (sim.wallPlugged) { if (away > 0.12f) result = (ActionId.Unplug, PartId.PowerCable); }
                    else if (away < 0.12f) result = (ActionId.Plug, PartId.PowerCable);
                    powerRig.drag = null;
                    break;
                }
                case DragKind.Panel:
                {
                    float away = Vector3.Distance(l, new Vector3(0f, 0.23f, 0.1045f));
                    if (!sim.panelOpen && away > 0.2f) result = (ActionId.OpenPanel, PartId.SidePanel);
                    else if (sim.panelOpen && away < 0.25f) result = (ActionId.ClosePanel, PartId.SidePanel);
                    panelDrag = null;
                    break;
                }
                case DragKind.HandRam:
                {
                    float bestDistance = 0.07f;
                    for (int i = 0; i < 4; i++)
                    {
                        var slot = parts[(PartId)((int)PartId.Ram1 + i)].transform.localPosition;
                        float distance = Vector2.Distance(new Vector2(l.x, l.y), new Vector2(slot.x, slot.y));
                        if (distance < bestDistance) { bestDistance = distance; result = (ActionId.RamPress, (PartId)((int)PartId.Ram1 + i)); }
                    }
                    ramDrag = null;
                    break;
                }
                case DragKind.HandDisk:
                {
                    var bay = parts[PartId.DiskBay].transform.localPosition;
                    if (Vector2.Distance(new Vector2(l.x, l.y), new Vector2(bay.x, bay.y)) < 0.1f) result = (ActionId.DiskInsert, PartId.DiskBay);
                    diskDrag = null;
                    break;
                }
            }
            return result;
        }

        // ---- per-frame sync ----

        public void ShowBoot(BootInfo info)
        {
            lastBoot = info;
            bootTime = 0f;
            hasBooted = true;
        }

        void Update()
        {
            if (sim == null) return;
            float dt = Time.deltaTime;
            float time = Time.time;

            // Glass panel: slides out and shrinks away when removed.
            panelT = Mathf.MoveTowards(panelT, sim.panelOpen ? 1f : 0f, dt * 2.2f);
            float s = Smooth(panelT);
            var panelPos = Vector3.Lerp(new Vector3(0, 0.23f, 0.1045f), new Vector3(0f, 0.0105f, 0.44f), s);
            panelPos.y += Mathf.Sin(s * Mathf.PI) * 0.14f;
            panel.localPosition = panelDrag ?? panelPos;
            panel.localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(-90f, 0f, 0f), s);

            rockerT = Mathf.MoveTowards(rockerT, sim.psuSwitchOn ? 1f : 0f, dt * 8f);
            rocker.localRotation = Quaternion.Euler(Mathf.Lerp(-16f, 16f, rockerT), 0, 0);

            // RAM sticks and clips.
            for (int i = 0; i < 4; i++)
            {
                var slot = sim.ram[i];
                stick[i].gameObject.SetActive(slot.state != RamState.Empty);
                stickLoose[i] = Mathf.MoveTowards(stickLoose[i], slot.state == RamState.Loose ? 1f : 0f, dt * 3f);
                float l = Smooth(stickLoose[i]);
                stick[i].localPosition = new Vector3(0, l * 0.007f, 0.023f + l * 0.012f);
                stick[i].localRotation = Quaternion.Euler(l * 6f, 0, 0);
                clipT[i] = Mathf.MoveTowards(clipT[i], slot.clipsOpen || slot.state == RamState.Loose ? 1f : 0f, dt * 5f);
                clipTop[i].localRotation = Quaternion.Euler(Smooth(clipT[i]) * 38f, 0, 0);
                clipBottom[i].localRotation = Quaternion.Euler(-Smooth(clipT[i]) * 38f, 0, 0);
                slotKey[i].gameObject.SetActive(sim.handRamGb > 0 && slot.state == RamState.Empty);
            }
            handStick.gameObject.SetActive(sim.handRamGb > 0);
            if (sim.handRamGb > 0)
            {
                handStick.localPosition = ramDrag ?? new Vector3(0.03f, 0.40f + Mathf.Sin(time * 2f) * 0.004f, 0.045f);
                handStick.localRotation = Quaternion.Euler(0, Mathf.Sin(time * 1.2f) * 10f, 0);
                handNotch.localPosition = new Vector3(0, sim.handNotchAligned ? -0.02f : 0.02f, -0.0155f);
            }

            // GPU lifts at one end when loose.
            gpuT = Mathf.MoveTowards(gpuT, sim.gpuSeated ? 1f : 0f, dt * 3f);
            float g = 1f - Smooth(gpuT);
            gpuBody.localPosition = new Vector3(-0.05f, 0.145f + g * 0.006f, -0.04f + g * 0.012f);
            gpuBody.localRotation = Quaternion.Euler(0, 0, g * 2.8f);

            // CPU cooler: lifts away when removed, paste shows underneath.
            coolerT = Mathf.MoveTowards(coolerT, sim.coolerMounted ? 1f : 0f, dt * 2.5f);
            float c = 1f - Smooth(coolerT);
            coolerBody.localPosition = new Vector3(-0.07f + c * 0.0f, 0.268f + c * 0.07f, c * 0.2f);
            coolerBody.localRotation = Quaternion.Euler(c * -25f, 0, 0);
            paste.gameObject.SetActive(!sim.coolerMounted && sim.paste != PasteState.None);
            if (paste.gameObject.activeSelf)
            {
                (float d, Color col) look = sim.paste switch
                {
                    PasteState.Dry => (0.03f, Gen.Hex(0xa39680)),
                    PasteState.Good => (0.028f, Gen.Hex(0xc9ced4)),
                    PasteState.Small => (0.011f, Gen.Hex(0xdfe3e8)),
                    _ => (0.036f, Gen.Hex(0xdfe3e8)),
                };
                paste.localScale = new Vector3(look.d, 0.0008f, look.d);
                var pb = new MaterialPropertyBlock();
                pb.SetColor(Gen.BaseColorId, look.col);
                pasteRenderer.SetPropertyBlock(pb);
            }

            diskSlide = Mathf.MoveTowards(diskSlide, sim.diskInBay ? 1f : 0f, dt * 2.5f);
            diskMounted.gameObject.SetActive(sim.diskInBay);
            diskMounted.localPosition = new Vector3(0, 0, Mathf.Lerp(0.1f, 0f, Smooth(diskSlide)));
            diskScrews.SetActive(sim.diskScrewed);
            diskHand.gameObject.SetActive(sim.handDisk);
            if (sim.handDisk)
            {
                diskHand.localPosition = diskDrag ?? new Vector3(0.12f, 0.40f + Mathf.Sin(time * 2f + 1f) * 0.004f, 0.12f);
                diskHand.localRotation = Quaternion.Euler(0, Mathf.Sin(time * 1.1f) * 12f, 0);
            }
            diskCable.filter.gameObject.SetActive(sim.diskInBay);

            foreach (var cable in cables) UpdateCable(cable, dt);
            if (cpuFanCableRig != null) cpuFanCableRig.filter.gameObject.SetActive(sim.coolerMounted);

            // Fans spin faster when clean and run only when the PC runs.
            foreach (var f in fans)
            {
                float dust = f.dust();
                if (scrubPart.HasValue && (f.part == scrubPart.Value || (scrubPart.Value == PartId.CpuCooler && f.part == PartId.CpuFan)))
                    dust *= 1f - scrubProgress;
                float target = f.spins() ? f.rpm * (1f - 0.7f * Mathf.Clamp01(dust)) / 60f * 360f : 0f;
                f.speed = Mathf.Lerp(f.speed, target, 1f - Mathf.Exp(-2.5f * dt));
                if (f.rotor != null) f.rotor.Rotate(0, 0, -f.speed * dt * 0.35f, Space.Self);
                if (f.dustRenderer != null)
                {
                    f.dustBlock.SetColor(Gen.BaseColorId, new Color(1, 1, 1, Mathf.Clamp01(dust) * 0.95f));
                    f.dustRenderer.SetPropertyBlock(f.dustBlock);
                }
            }

            // RGB lights: a slow rainbow while the PC runs, dim when it is off.
            for (int i = 0; i < rgb.Count; i++)
            {
                if (rgb[i] == null) continue;
                var col = sim.running ? Led(time * 0.15f + i * 0.07f) : Color.black;
                ledBlock.SetColor(Gen.EmissionId, col * 1.6f);
                ledBlock.SetColor(Gen.BaseColorId, sim.running ? col : new Color(0.08f, 0.08f, 0.09f));
                rgb[i].SetPropertyBlock(ledBlock);
            }
            var ledColor = sim.running ? new Color(0.2f, 1f, 0.45f) : sim.PowerReachesBoard ? new Color(0.9f, 0.3f, 0.1f) : Color.black;
            ledBlock.SetColor(Gen.EmissionId, ledColor * 1.5f);
            ledBlock.SetColor(Gen.BaseColorId, ledColor);
            powerLed.GetComponent<Renderer>().SetPropertyBlock(ledBlock);

            if (wallGroup != null && viewCamera != null)
                wallGroup.SetActive(root.InverseTransformPoint(viewCamera.transform.position).z > -0.5f);
            UpdateHotspots(time);
            fx.Smoke(sim.running && sim.temp > PcSim.HotLimit, (anchors.TryGetValue(PartId.CpuCooler, out var coolerAt) ? coolerAt : new Vector3(-0.07f, 0.27f, 0f)) + Vector3.up * 0.07f);
            UpdateMonitor(dt);
        }

        void UpdateMonitor(float dt)
        {
            bootTime += dt;
            Color screen;
            string title = "", body = "", small = "";
            bool showPicture = false;
            if (!sim.running || !hasBooted)
            {
                screen = new Color(0.02f, 0.025f, 0.03f);
                if (!sim.running && sim.PowerReachesBoard && hasBooted && lastBoot.kind == BootKind.Overheat) { title = "!"; body = "Apagado por temperatura"; screen = new Color(0.25f, 0.04f, 0.04f); }
            }
            else if (bootTime < 1.4f)
            {
                screen = new Color(0.02f, 0.03f, 0.05f);
                title = "POST";
                body = bootTime < 0.7f ? "Comprobando memoria..." : "Iniciando sistema...";
                small = sim.InstalledRamGb + " GB RAM · prueba 42/42";
            }
            else if (sim.video != VideoPort.Gpu)
            {
                screen = new Color(0.05f, 0.1f, 0.35f);
                title = "Sin señal";
                body = "Comprueba el cable de video";
            }
            else
            {
                screen = new Color(0.08f, 0.42f, 0.5f);
                title = "Taller PC";
                body = "Todo en orden";
                showPicture = true;
                small = sim.InstalledRamGb + " GB RAM · " + Mathf.RoundToInt(sim.temp) + " °C";
            }
            wallpaperQuad.gameObject.SetActive(showPicture);
            screenBlock.SetColor(Gen.EmissionId, screen * 1.2f);
            screenBlock.SetColor(Gen.BaseColorId, screen);
            screenRenderer.SetPropertyBlock(screenBlock);
            screenTitle.text = title;
            screenBody.text = body;
            screenSmall.text = small;
        }

        // ---- camera presets ----

        public struct View
        {
            public Vector3 target;
            public float yaw, pitch, distance;
        }

        /// <summary>Where the camera should look for a part. Yaw 0 looks through the glass, 90 at the front, -90 at the rear.</summary>
        public static View ViewFor(PartId? part)
        {
            if (part == null) return new View { target = new Vector3(-0.01f, 0.22f, 0f), yaw = 24f, pitch = 16f, distance = 2.0f };
            switch (part.Value)
            {
                case PartId.Ram1: case PartId.Ram2: case PartId.Ram3: case PartId.Ram4:
                    return new View { target = new Vector3(0.03f, 0.27f, -0.06f), yaw = 8f, pitch = 8f, distance = 0.85f };
                case PartId.CpuCooler: case PartId.CpuFan: case PartId.CpuFanHeader:
                    return new View { target = new Vector3(-0.07f, 0.27f, -0.03f), yaw = 10f, pitch = 12f, distance = 0.8f };
                case PartId.DiskBay:
                    return new View { target = new Vector3(0.12f, 0.06f, 0f), yaw = 22f, pitch = 16f, distance = 1.0f };
                case PartId.Gpu:
                    return new View { target = new Vector3(-0.05f, 0.145f, -0.03f), yaw = 12f, pitch = 14f, distance = 0.9f };
                case PartId.FrontHeader:
                    return new View { target = new Vector3(0.1f, 0.15f, -0.07f), yaw = 15f, pitch = 10f, distance = 0.8f };
                case PartId.Motherboard:
                    return new View { target = new Vector3(-0.04f, 0.215f, -0.05f), yaw = 10f, pitch = 10f, distance = 0.8f };
                case PartId.FanFront:
                    return new View { target = new Vector3(0.2f, 0.25f, 0f), yaw = 78f, pitch = 14f, distance = 1.05f };
                case PartId.PowerButton:
                    return new View { target = new Vector3(0.22f, 0.36f, 0f), yaw = 62f, pitch = 14f, distance = 1.6f };
                case PartId.FanRear:
                    return new View { target = new Vector3(-0.2f, 0.3f, 0f), yaw = -75f, pitch = 14f, distance = 1.1f };
                case PartId.PowerCable:
                    return new View { target = new Vector3(-0.42f, 0.03f, 0.1f), yaw = -80f, pitch = 30f, distance = 1.0f };
                case PartId.PsuSwitch:
                    return new View { target = new Vector3(-0.3f, 0.08f, 0.04f), yaw = -62f, pitch = 22f, distance = 1.25f };
                case PartId.VideoCable:
                    return new View { target = new Vector3(-0.3f, 0.18f, -0.1f), yaw = -62f, pitch = 18f, distance = 1.0f };
                case PartId.Monitor:
                    return new View { target = new Vector3(-0.72f, 0.28f, -0.2f), yaw = 5f, pitch = 8f, distance = 1.1f };
                case PartId.Psu: case PartId.PsuFan:
                    return new View { target = new Vector3(-0.1f, 0.05f, 0.05f), yaw = 15f, pitch = 14f, distance = 0.7f };
                default:
                    return new View { target = new Vector3(-0.01f, 0.22f, 0f), yaw = 24f, pitch = 16f, distance = 2.0f };
            }
        }
    }
}
