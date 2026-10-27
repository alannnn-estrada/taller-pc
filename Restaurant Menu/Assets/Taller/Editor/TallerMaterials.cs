using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Template materials kept as assets so their shader variants (emission included) survive player builds.</summary>
public static class TallerMaterials
{
    const string Folder = "Assets/Resources/Taller";

    [MenuItem("Taller/Build Materials")]
    public static void Build()
    {
        Directory.CreateDirectory(Folder);

        var lit = Create("TLit", "Universal Render Pipeline/Lit");
        lit.EnableKeyword("_EMISSION");
        lit.SetColor("_EmissionColor", Color.black);
        lit.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        Save(lit);

        var alpha = Create("TLitTransparent", "Universal Render Pipeline/Lit");
        alpha.SetFloat("_Surface", 1);
        alpha.SetFloat("_Blend", 0);
        alpha.SetFloat("_SrcBlend", 5);
        alpha.SetFloat("_DstBlend", 10);
        alpha.SetFloat("_SrcBlendAlpha", 1);
        alpha.SetFloat("_DstBlendAlpha", 10);
        alpha.SetFloat("_ZWrite", 0);
        alpha.SetFloat("_Smoothness", 0f);
        alpha.SetOverrideTag("RenderType", "Transparent");
        alpha.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        alpha.SetShaderPassEnabled("ShadowCaster", false);
        alpha.renderQueue = 3000;
        Save(alpha);

        Save(Create("TGlass", "Taller/Glass"));

        var fx = Create("TFx", "Universal Render Pipeline/Particles/Unlit");
        fx.SetFloat("_Surface", 1);
        fx.SetFloat("_Blend", 0);
        fx.SetFloat("_SrcBlend", 5);
        fx.SetFloat("_DstBlend", 10);
        fx.SetFloat("_ZWrite", 0);
        fx.SetOverrideTag("RenderType", "Transparent");
        fx.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        fx.renderQueue = 3000;
        Save(fx);
        AssetDatabase.SaveAssets();
        Debug.Log("Taller: materials built in " + Folder);
    }

    static Material Create(string name, string shader)
    {
        var s = Shader.Find(shader);
        if (s == null) throw new System.InvalidOperationException("Shader not found: " + shader);
        return new Material(s) { name = name };
    }

    static void Save(Material m)
    {
        string path = $"{Folder}/{m.name}.mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
    }
}
