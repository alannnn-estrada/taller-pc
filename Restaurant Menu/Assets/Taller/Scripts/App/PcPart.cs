using System.Linq;
using UnityEngine;

namespace Taller
{
    /// <summary>A tappable piece of the PC. Pulses with an emissive glow while selected.</summary>
    public class PcPart : MonoBehaviour
    {
        public PartId id;

        Renderer[] renderers;
        MaterialPropertyBlock block;
        bool selected;
        public bool Selected => selected;

        /// <summary>Gathers the renderers that belong to this part (not to a nested part, not LEDs or dust).</summary>
        public void Collect()
        {
            renderers = GetComponentsInChildren<Renderer>(true)
                .Where(r => r.GetComponent<NoGlow>() == null && r.GetComponentInParent<PcPart>() == this)
                .ToArray();
            block = new MaterialPropertyBlock();
        }

        public void SetSelected(bool value)
        {
            selected = value;
            if (!value) Apply(Color.black);
        }

        void Update()
        {
            if (!selected) return;
            float k = 0.3f + 0.3f * Mathf.Sin(Time.unscaledTime * 5f);
            Apply(new Color(1f, 0.42f, 0.08f) * k * 1.6f);
        }

        void Apply(Color color)
        {
            if (renderers == null) return;
            block.SetColor(Gen.EmissionId, color);
            foreach (var r in renderers) if (r != null) r.SetPropertyBlock(block);
        }
    }
}
