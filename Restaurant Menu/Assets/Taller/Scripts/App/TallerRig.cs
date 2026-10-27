using System;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Vuforia;

namespace Taller
{
    public enum ViewMode { Table, Ar }

    /// <summary>
    /// Shows the PC either on a virtual table (own camera, drag to orbit, pinch to zoom) or on the printed marker through Vuforia,
    /// and reports which part the player tapped.
    /// </summary>
    public class TallerRig : MonoBehaviour
    {
        public Camera tableCamera;
        public Camera arCamera;
        public VuforiaBehaviour vuforia;
        [Tooltip("Printed width of the marker in metres.")]
        public float markerWidth = 0.15f;
        [Tooltip("Scale of the whole scene on the marker (the desk scene is about 1.5 m wide).")]
        public float arScale = 0.2f;

        public PcView pc;
        public event Action<PartId?> Tapped;
        public event Action StateChanged;

        public ViewMode Mode { get; private set; } = ViewMode.Table;
        public bool Tracked { get; private set; }
        public string ArError { get; private set; }
        /// <summary>Fraction of the screen height covered by the bottom sheet.</summary>
        public float SheetFraction { get; set; } = 0.3f;
        public bool autoOrbit;

        Transform holder;
        ImageTargetBehaviour target;
        PcView.View goal = PcView.ViewFor(null);
        float yaw, pitch, distance;
        Vector3 look;
        float zoom = 1f;
        float pinchStart;
        float arYaw = 180f;
        bool everTracked;
        public bool EverTracked => everTracked;
        Vector2 pressPos;
        float pressTime;
        bool pressing, dragged, startedOnUi;

        void Awake()
        {
            holder = new GameObject("Stage").transform;
            holder.SetParent(transform, false);
            pc.transform.SetParent(holder, false);
            var v = PcView.ViewFor(null);
            yaw = v.yaw; pitch = v.pitch; distance = v.distance; look = v.target;
        }

        void Start()
        {
            var app = VuforiaApplication.Instance;
            app.OnVuforiaInitialized += OnInitialized;
            app.OnVuforiaStarted += CreateTarget;
            SetMode(ViewMode.Table);
        }

        void OnDestroy()
        {
            var app = VuforiaApplication.Instance;
            if (app == null) return;
            app.OnVuforiaInitialized -= OnInitialized;
            app.OnVuforiaStarted -= CreateTarget;
        }

        void OnInitialized(VuforiaInitError error)
        {
            ArError = error == VuforiaInitError.NONE ? null : error.ToString();
            StateChanged?.Invoke();
        }

        void CreateTarget()
        {
            if (target != null) return;
            var texture = Resources.Load<Texture2D>("Taller/Marker");
            target = VuforiaBehaviour.Instance.ObserverFactory.CreateImageTarget(texture, markerWidth, "TallerMarker");
            if (target == null) { ArError = "No se pudo crear el marcador"; StateChanged?.Invoke(); return; }
            target.OnTargetStatusChanged += (_, status) =>
            {
                Tracked = status.Status is Status.TRACKED or Status.EXTENDED_TRACKED;
                everTracked |= Tracked;
                if (Mode == ViewMode.Ar) pc.gameObject.SetActive(everTracked);
                StateChanged?.Invoke();
            };
            if (Mode == ViewMode.Ar) Place();
        }

        public void SetMode(ViewMode mode)
        {
            Mode = mode;
            bool ar = mode == ViewMode.Ar;
            tableCamera.enabled = !ar;
            arCamera.enabled = ar;
            if (vuforia != null) vuforia.enabled = ar;
            Place();
            StateChanged?.Invoke();
        }

        void Place()
        {
            if (Mode == ViewMode.Ar)
            {
                if (target != null) holder.SetParent(target.transform, false);
                holder.localPosition = Vector3.zero;
                holder.localScale = Vector3.one * arScale * zoom;
                pc.SetAr(true);
                pc.gameObject.SetActive(everTracked);
            }
            else
            {
                holder.SetParent(transform, false);
                holder.localPosition = Vector3.zero;
                holder.localRotation = Quaternion.identity;
                holder.localScale = Vector3.one;
                pc.SetAr(false);
                pc.gameObject.SetActive(true);
            }
        }

        // ---- camera ----

        public void Focus(PartId? part)
        {
            goal = PcView.ViewFor(part);
            zoom = 1f;
        }

        /// <summary>0 = glass side, 1 = front of the case, 2 = back of the case.</summary>
        public void ViewPreset(int index)
        {
            if (Mode == ViewMode.Ar)
            {
                arYaw = index == 1 ? 90f : index == 2 ? 270f : 180f;
                return;
            }
            goal = PcView.ViewFor(null);
            goal.yaw = index == 1 ? 88f : index == 2 ? -88f : 24f;
            goal.distance = index == 0 ? 2.0f : 1.5f;
            zoom = 1f;
        }

        public void Showcase()
        {
            Focus(null);
            goal.distance *= 1.65f;
            goal.pitch = 14f;
            autoOrbit = true;
        }

        void LateUpdate()
        {
            pc.viewCamera = Mode == ViewMode.Table ? tableCamera : arCamera;
            if (Mode != ViewMode.Table) { holder.localRotation = Quaternion.Euler(0, arYaw, 0); return; }
            if (autoOrbit && !pressing) goal.yaw += 9f * Time.unscaledDeltaTime;
            float k = 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime);
            yaw = Mathf.LerpAngle(yaw, goal.yaw, pressing && dragged ? 0f : k);
            pitch = Mathf.Lerp(pitch, goal.pitch, pressing && dragged ? 0f : k);
            float narrow = Mathf.Max(1f, 0.5625f / Mathf.Max(tableCamera.aspect, 0.2f));
            distance = Mathf.Lerp(distance, goal.distance * zoom * narrow, k);
            look = Vector3.Lerp(look, goal.target, k);

            float vfov = tableCamera.fieldOfView * Mathf.Deg2Rad;
            float viewHeight = 2f * distance * Mathf.Tan(vfov / 2f);
            float freeCentre = (SheetFraction + 0.88f) / 2f;
            var shifted = look - Vector3.up * (freeCentre - 0.5f) * viewHeight;
            float ry = yaw * Mathf.Deg2Rad, rp = pitch * Mathf.Deg2Rad;
            var dir = new Vector3(Mathf.Sin(ry) * Mathf.Cos(rp), Mathf.Sin(rp), Mathf.Cos(ry) * Mathf.Cos(rp));
            tableCamera.transform.position = shifted + dir * distance;
            tableCamera.transform.LookAt(shifted);
            if (shakeLeft > 0f)
            {
                shakeLeft -= Time.unscaledDeltaTime;
                tableCamera.transform.position += UnityEngine.Random.insideUnitSphere * shakeAmp * Mathf.Clamp01(shakeLeft / Mathf.Max(shakeTime, 0.01f));
            }
        }

        // ---- input ----

        void Update()
        {
            var pointer = Pointer.current;
            if (pointer == null) return;

            var touch = Touchscreen.current;
            int touches = touch == null ? 0 : touch.touches.Count(t => t.press.isPressed);
            if (touches >= 2)
            {
                var a = touch.touches.Where(t => t.press.isPressed).Take(2).ToArray();
                float d = Vector2.Distance(a[0].position.ReadValue(), a[1].position.ReadValue());
                if (pinchStart > 0f) Zoom(pinchStart / Mathf.Max(d, 1f));
                pinchStart = d;
                pressing = false;
                return;
            }
            pinchStart = 0f;

            if (Mouse.current != null && !OverUi())
            {
                float scroll = Mouse.current.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f) Zoom(1f - Mathf.Sign(scroll) * 0.07f);
            }

            var pos = pointer.position.ReadValue();
            if (pointer.press.wasPressedThisFrame)
            {
                pressing = true;
                dragged = false;
                pressPos = pos;
                pressTime = Time.unscaledTime;
                startedOnUi = OverUi();
                dragActive = false;
                dragKind = startedOnUi || scrubPart.HasValue ? DragKind.None : FindHandle(pos);
            }
            if (pressing && !startedOnUi && pointer.press.isPressed)
            {
                var delta = pointer.delta.ReadValue();
                if (!dragged && Vector2.Distance(pos, pressPos) > Mathf.Max(14f, Screen.dpi * 0.07f)) dragged = true;
                if (dragged)
                {
                    if (scrubPart.HasValue) ScrubMove(pos, delta);
                    else if (dragKind != DragKind.None) CarryMove(pos);
                    else if (Mode == ViewMode.Table)
                    {
                        goal.yaw -= delta.x * 0.3f;
                        goal.pitch = Mathf.Clamp(goal.pitch + delta.y * 0.2f, -4f, 78f);
                        yaw = goal.yaw;
                        pitch = goal.pitch;
                        Orbited?.Invoke();
                    }
                    else { arYaw -= delta.x * 0.4f; Orbited?.Invoke(); }
                }
            }
            if (pressing && pointer.press.wasReleasedThisFrame)
            {
                pressing = false;
                if (dragActive) CarryEnd();
                else if (!startedOnUi && !dragged && Time.unscaledTime - pressTime < 0.6f) Pick(pos);
            }
        }

        // ---- carrying and scrubbing ----

        public event Action<ActionId, PartId> Gesture;
        public event Action<PartId> ScrubDone;
        public event Action Orbited;
        public event Action<string> Egg;

        /// <summary>True when the camera (or the model on the marker) shows the back of the case.</summary>
        public bool ViewIsRear => Mode == ViewMode.Table
            ? Mathf.Abs(Mathf.DeltaAngle(yaw, -88f)) < 55f
            : Mathf.Abs(Mathf.DeltaAngle(arYaw, 270f)) < 55f;

        public PartId? scrubPart;
        public float scrubProgress;
        DragKind dragKind;
        bool dragActive;
        Plane dragPlane;
        Vector3 dragPoint;
        float nextPuff;
        float shakeLeft, shakeTime, shakeAmp;

        Camera ActiveCamera => Mode == ViewMode.Table ? tableCamera : arCamera;

        public void Shake(float amplitude, float seconds)
        {
            shakeAmp = amplitude;
            shakeTime = shakeLeft = seconds;
        }

        DragKind FindHandle(Vector2 screen)
        {
            var ray = ActiveCamera.ScreenPointToRay(screen);
            float scale = Mathf.Max(holder.lossyScale.x, 0.01f);
            var hits = Physics.SphereCastAll(ray, 0.012f * scale, 20f);
            if (hits.Length == 0) return DragKind.None;
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            float limit = hits[0].distance + 0.06f * scale;
            foreach (var h in hits)
            {
                if (h.distance > limit) break;
                var handle = h.collider.GetComponentInParent<DragHandle>();
                if (handle != null && pc.CanDrag(handle.kind)) return handle.kind;
            }
            return DragKind.None;
        }

        void CarryMove(Vector2 screen)
        {
            var cam = ActiveCamera;
            var ray = cam.ScreenPointToRay(screen);
            if (!dragActive)
            {
                dragActive = true;
                var anchor = pc.DragAnchor(dragKind);
                dragPlane = pc.DragOnFloorPlane(dragKind) ? new Plane(pc.root.up, anchor) : new Plane(-cam.transform.forward, anchor);
                Haptics.Tap(14);
            }
            if (dragPlane.Raycast(ray, out float d))
            {
                dragPoint = ray.GetPoint(d);
                pc.DragMove(dragKind, dragPoint);
            }
        }

        void CarryEnd()
        {
            var result = pc.DragEnd(dragKind, dragPoint);
            dragActive = false;
            dragKind = DragKind.None;
            if (result.HasValue) Gesture?.Invoke(result.Value.action, result.Value.part);
        }

        public void BeginScrub(PartId part)
        {
            scrubPart = part;
            scrubProgress = 0f;
            pc.scrubPart = part;
            pc.scrubProgress = 0f;
        }

        public void EndScrub()
        {
            scrubPart = null;
            scrubProgress = 0f;
            pc.scrubPart = null;
            pc.scrubProgress = 0f;
        }

        bool ScrubTarget(PartId id) => scrubPart.HasValue && (id == scrubPart.Value
            || (scrubPart.Value == PartId.CpuFan && id == PartId.CpuCooler) || (scrubPart.Value == PartId.CpuCooler && id == PartId.CpuFan));

        void ScrubMove(Vector2 screen, Vector2 delta)
        {
            var ray = ActiveCamera.ScreenPointToRay(screen);
            float scale = Mathf.Max(holder.lossyScale.x, 0.01f);
            bool over = false;
            Vector3 point = default;
            foreach (var h in Physics.SphereCastAll(ray, 0.012f * scale, 20f))
            {
                var part = h.collider.GetComponentInParent<PcPart>();
                if (part != null && ScrubTarget(part.id)) { over = true; point = h.point; break; }
            }
            if (!over) return;
            scrubProgress = Mathf.Clamp01(scrubProgress + delta.magnitude / (Screen.height * 0.9f));
            pc.scrubProgress = scrubProgress;
            if (Time.unscaledTime > nextPuff)
            {
                nextPuff = Time.unscaledTime + 0.09f;
                pc.PuffAtWorld(point);
                Haptics.Tap(5);
            }
            if (scrubProgress >= 1f && scrubPart.HasValue) ScrubDone?.Invoke(scrubPart.Value);
        }

        void Zoom(float factor)
        {
            if (Mode == ViewMode.Table) zoom = Mathf.Clamp(zoom * factor, 0.35f, 2.2f);
            else
            {
                zoom = Mathf.Clamp(zoom / factor, 0.5f, 3f);
                holder.localScale = Vector3.one * arScale * zoom;
            }
        }

        void Pick(Vector2 screen)
        {
            if (scrubPart.HasValue) return;
            var cam = Mode == ViewMode.Table ? tableCamera : arCamera;
            var ray = cam.ScreenPointToRay(screen);
            PartId? hit = null;
            float scale = Mathf.Max(holder.lossyScale.x, 0.01f);
            var hits = Physics.SphereCastAll(ray, 0.012f * scale, 20f);
            if (hits.Length > 0)
            {
                Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                float limit = hits[0].distance + 0.06f * scale;
                int best = int.MinValue;
                var egg = hits[0].collider.GetComponentInParent<EasterEgg>();
                if (egg != null) { Egg?.Invoke(egg.key); return; }
                foreach (var h in hits)
                {
                    if (h.distance > limit) break;
                    var part = h.collider.GetComponentInParent<PcPart>();
                    if (part == null) continue;
                    int priority = Priority(part.id);
                    if (priority > best) { best = priority; hit = part.id; }
                }
            }
            Tapped?.Invoke(hit);
        }

        /// <summary>Small controls win over the cables and big surfaces next to them.</summary>
        static int Priority(PartId id) => id switch
        {
            PartId.PsuSwitch or PartId.PowerButton or PartId.FrontHeader or PartId.CpuFanHeader => 3,
            PartId.VideoCable or PartId.PowerCable or PartId.DiskBay => 2,
            PartId.Chassis or PartId.SidePanel => 0,
            _ => 1,
        };

        static bool OverUi()
        {
            var es = EventSystem.current;
            if (es == null) return false;
            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.isPressed)
                return es.IsPointerOverGameObject(touch.primaryTouch.touchId.ReadValue());
            return es.IsPointerOverGameObject();
        }
    }
}
