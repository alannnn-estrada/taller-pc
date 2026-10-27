using UnityEngine;

namespace Taller
{
    /// <summary>Small particle effects (sparks, dust puffs, smoke) that live under the PC, so they scale with it on the marker.</summary>
    public class Fx
    {
        readonly ParticleSystem sparks, puff, smoke;

        public Fx(Transform parent)
        {
            var tex = Gen.Radial(64, Color.white, new Color(1f, 1f, 1f, 0f));
            tex.name = "FxSoft";
            var template = Resources.Load<Material>("Taller/TFx");
            Material Mat()
            {
                if (template == null) return Gen.Alpha(tex);
                var m = new Material(template);
                m.mainTexture = tex;
                m.SetTexture("_BaseMap", tex);
                return m;
            }
            sparks = Make(parent, "Sparks", Mat(), new Color(1f, 0.82f, 0.3f), 0.4f, 0.22f, 0.012f, 0.2f, 0.5f, 0f);
            puff = Make(parent, "Puff", Mat(), new Color(0.86f, 0.84f, 0.8f), 0.95f, 0.05f, 0.03f, 2.4f, -0.02f, 0f);
            smoke = Make(parent, "Smoke", Mat(), new Color(0.3f, 0.3f, 0.32f), 2.4f, 0.07f, 0.04f, 3.2f, -0.03f, 0f);
        }

        static ParticleSystem Make(Transform parent, string name, Material mat, Color color, float life, float speed, float size, float growth, float gravity, float rate)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = life;
            main.startSpeed = speed;
            main.startSize = size;
            main.startColor = color;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 240;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.004f;
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var grow = ps.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, growth)));
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mat;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }

        public void Spark(Vector3 local)
        {
            sparks.transform.localPosition = local;
            sparks.Emit(16);
        }

        public void Puff(Vector3 local, int count = 5)
        {
            puff.transform.localPosition = local;
            puff.Emit(count);
        }

        public void Smoke(bool on, Vector3 local)
        {
            smoke.transform.localPosition = local;
            var emission = smoke.emission;
            emission.rateOverTime = on ? 14f : 0f;
            if (!smoke.isPlaying) smoke.Play();
        }
    }
}
