using UnityEngine;

namespace Taller
{
    /// <summary>Places the downloaded Sketchfab parts (prefabs in Resources/Taller/Models) inside the PC, fitted to the space the procedural part used.</summary>
    public static class ModelKit
    {
        public static bool Available(string name) => Resources.Load<GameObject>("Taller/Models/" + name) != null;

        /// <summary>
        /// Instantiates the model rotated by <paramref name="rot"/> and uniformly scaled so it fits <paramref name="box"/> (size in the
        /// parent's space), centred on <paramref name="pos"/>. Returns the holder; the model is its only child.
        /// </summary>
        public static Transform Place(string name, Transform parent, Vector3 pos, Quaternion rot, Vector3 box, string holderName = null, bool stretch = false, params string[] hide)
        {
            var prefab = Resources.Load<GameObject>("Taller/Models/" + name);
            if (prefab == null) return null;
            var holder = new GameObject(holderName ?? name).transform;
            holder.SetParent(parent, false);
            holder.localPosition = pos;
            var scaler = new GameObject("Scale").transform;
            scaler.SetParent(holder, false);
            var model = Object.Instantiate(prefab, scaler, false).transform;
            model.name = name;
            model.localRotation = rot;
            model.localScale = Vector3.one;
            model.localPosition = Vector3.zero;
            foreach (var h in hide) Find(model, h)?.gameObject.SetActive(false);

            if (!TryBounds(holder, model, out var min, out var max)) return holder;
            var size = max - min;
            float k = Mathf.Min(box.x / Mathf.Max(size.x, 1e-6f), box.y / Mathf.Max(size.y, 1e-6f), box.z / Mathf.Max(size.z, 1e-6f));
            var scale = stretch ? new Vector3(box.x / Mathf.Max(size.x, 1e-6f), box.y / Mathf.Max(size.y, 1e-6f), box.z / Mathf.Max(size.z, 1e-6f)) : Vector3.one * k;
            scaler.localScale = scale;
            model.localPosition = -(min + max) * 0.5f;
            return holder;
        }

        static bool TryBounds(Transform space, Transform model, out Vector3 min, out Vector3 max)
        {
            min = Vector3.one * float.MaxValue;
            max = Vector3.one * float.MinValue;
            bool any = false;
            var toSpace = space.worldToLocalMatrix;
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null || !mf.gameObject.activeInHierarchy) continue;
                var b = mf.sharedMesh.bounds;
                var m = toSpace * mf.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = m.MultiplyPoint3x4(c);
                    min = Vector3.Min(min, p);
                    max = Vector3.Max(max, p);
                    any = true;
                }
            }
            return any;
        }

        public static Transform Find(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }
    }
}
