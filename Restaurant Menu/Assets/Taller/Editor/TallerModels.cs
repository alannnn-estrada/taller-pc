using System.IO;
using UnityEditor;
using UnityEngine;

namespace Taller.EditorTools
{
    /// <summary>Turns the imported Sketchfab GLBs into prefabs on URP Lit materials (the glTFast shader graph renders cyan on this URP version).</summary>
    public static class TallerModels
    {
        const string Source = "Assets/Taller/Models/";
        const string MatDir = "Assets/Taller/Models/Materials/";
        const string PrefabDir = "Assets/Resources/Taller/Models/";
        static readonly string[] Names = { "ram", "fan", "cooler", "plant", "mug", "tools", "keyboard" };

        [MenuItem("Taller/Build Model Prefabs")]
        public static void Build()
        {
            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory(PrefabDir);
            foreach (var name in Names)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Source + name + ".glb");
                if (asset == null) { Debug.LogWarning("Taller: missing " + name); continue; }
                var instance = (GameObject)Object.Instantiate(asset);
                instance.name = name;
                foreach (var r in instance.GetComponentsInChildren<Renderer>(true))
                {
                    var shared = r.sharedMaterials;
                    for (int i = 0; i < shared.Length; i++) shared[i] = Convert(name, shared[i]);
                    r.sharedMaterials = shared;
                }
                PrefabUtility.SaveAsPrefabAsset(instance, PrefabDir + name + ".prefab");
                Object.DestroyImmediate(instance);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Taller: model prefabs built");
        }

        static Material Convert(string model, Material src)
        {
            if (src == null) return null;
            string safe = string.Concat(src.name.Split(Path.GetInvalidFileNameChars())).Replace(' ', '_');
            string path = MatDir + model + "_" + safe + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }

            var color = src.HasProperty("baseColorFactor") ? src.GetColor("baseColorFactor") : Color.white;
            mat.SetColor("_BaseColor", color);
            var tex = src.HasProperty("baseColorTexture") ? src.GetTexture("baseColorTexture") : null;
            mat.SetTexture("_BaseMap", tex);
            if (tex != null) mat.SetTextureScale("_BaseMap", src.GetTextureScale("baseColorTexture"));
            if (tex != null) mat.SetTextureOffset("_BaseMap", src.GetTextureOffset("baseColorTexture"));

            float metal = src.HasProperty("metallicFactor") ? src.GetFloat("metallicFactor") : 0f;
            float rough = src.HasProperty("roughnessFactor") ? src.GetFloat("roughnessFactor") : 0.6f;
            mat.SetFloat("_Metallic", Mathf.Clamp01(metal));
            mat.SetFloat("_Smoothness", Mathf.Clamp01(1f - rough));

            var normal = src.HasProperty("normalTexture") ? src.GetTexture("normalTexture") : null;
            mat.SetTexture("_BumpMap", normal);
            if (normal != null) mat.EnableKeyword("_NORMALMAP"); else mat.DisableKeyword("_NORMALMAP");

            var emissive = src.HasProperty("emissiveFactor") ? src.GetColor("emissiveFactor") : Color.black;
            var emissiveTex = src.HasProperty("emissiveTexture") ? src.GetTexture("emissiveTexture") : null;
            bool glows = emissive.maxColorComponent > 0.01f || emissiveTex != null;
            mat.SetColor("_EmissionColor", glows ? (emissiveTex != null && emissive.maxColorComponent < 0.01f ? Color.white : emissive) : Color.black);
            mat.SetTexture("_EmissionMap", emissiveTex);
            mat.EnableKeyword("_EMISSION"); // always on so the part highlight can glow through a property block
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;

            bool blend = src.HasProperty("_Surface") && src.GetFloat("_Surface") > 0.5f;
            bool clip = src.HasProperty("_AlphaClip") && src.GetFloat("_AlphaClip") > 0.5f;
            mat.SetFloat("_Surface", blend ? 1f : 0f);
            mat.SetFloat("_AlphaClip", clip ? 1f : 0f);
            if (clip) { mat.SetFloat("_Cutoff", src.GetFloat("alphaCutoff")); mat.EnableKeyword("_ALPHATEST_ON"); } else mat.DisableKeyword("_ALPHATEST_ON");
            if (blend)
            {
                mat.SetFloat("_Blend", 0f);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0f);
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            else
            {
                mat.SetOverrideTag("RenderType", "Opaque");
                mat.SetFloat("_SrcBlend", 1f);
                mat.SetFloat("_DstBlend", 0f);
                mat.SetFloat("_ZWrite", 1f);
                mat.renderQueue = clip ? (int)UnityEngine.Rendering.RenderQueue.AlphaTest : -1;
                mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            mat.SetFloat("_Cull", src.HasProperty("_Cull") ? src.GetFloat("_Cull") : 2f);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
