using Taller;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Vuforia;

public static class TallerSceneBuilder
{
    const string ScenePath = "Assets/Taller/Scenes/Taller.unity";
    const string SkyPath = "Assets/Taller/TallerSky.mat";

    [MenuItem("Taller/Build Scene")]
    public static void Build()
    {
        MakeMarkerReadable();
        System.IO.Directory.CreateDirectory("Assets/Taller/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // AR camera: Vuforia drives it; off until the player chooses AR.
        var arGo = new GameObject("AR Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
        var ar = arGo.GetComponent<Camera>();
        ar.clearFlags = CameraClearFlags.SolidColor;
        ar.backgroundColor = Color.black;
        ar.nearClipPlane = 0.01f;
        ar.farClipPlane = 20f;
        ar.enabled = false;
        var vuforia = arGo.AddComponent<VuforiaBehaviour>();
        vuforia.enabled = false;

        var tableGo = new GameObject("Table Camera", typeof(Camera));
        var table = tableGo.GetComponent<Camera>();
        table.clearFlags = CameraClearFlags.SolidColor;
        table.backgroundColor = new Color(0.176f, 0.31f, 0.333f);
        table.fieldOfView = 34f;
        table.nearClipPlane = 0.02f;
        table.farClipPlane = 30f;

        var key = new GameObject("Key Light", typeof(Light));
        var kl = key.GetComponent<Light>();
        kl.type = LightType.Directional;
        kl.intensity = 1.35f;
        kl.color = new Color(1f, 0.97f, 0.92f);
        kl.shadows = LightShadows.None;
        key.transform.rotation = Quaternion.Euler(52f, -38f, 0f);

        var fill = new GameObject("Fill Light", typeof(Light));
        var fl = fill.GetComponent<Light>();
        fl.type = LightType.Directional;
        fl.intensity = 0.55f;
        fl.color = new Color(0.75f, 0.88f, 0.9f);
        fl.shadows = LightShadows.None;
        fill.transform.rotation = Quaternion.Euler(20f, 145f, 0f);

        RenderSettings.skybox = Sky();
        RenderSettings.ambientMode = AmbientMode.Skybox;
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;

        var app = new GameObject("TallerApp");
        var audio = app.AddComponent<AudioKit>();
        var rigGo = new GameObject("Rig");
        rigGo.transform.SetParent(app.transform, false);
        var pcGo = new GameObject("PcView");
        pcGo.transform.SetParent(rigGo.transform, false);
        var pc = pcGo.AddComponent<PcView>();
        var rig = rigGo.AddComponent<TallerRig>();
        rig.tableCamera = table;
        rig.arCamera = ar;
        rig.vuforia = vuforia;
        rig.pc = pc;
        var controller = app.AddComponent<TallerApp>();
        controller.rig = rig;
        controller.pc = pc;
        controller.audio = audio;
        var uiType = System.Type.GetType("Taller.TallerUi, Assembly-CSharp");
        if (uiType != null)
        {
            var ui = app.AddComponent(uiType);
            uiType.GetField("app").SetValue(ui, controller);
        }

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        Debug.Log("Taller: built " + ScenePath);
    }

    static Material Sky()
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(SkyPath);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Skybox/Procedural"));
            AssetDatabase.CreateAsset(mat, SkyPath);
        }
        mat.SetFloat("_SunDisk", 0f);
        mat.SetColor("_SkyTint", new Color(0.72f, 0.7f, 0.62f));
        mat.SetColor("_GroundColor", new Color(0.32f, 0.27f, 0.22f));
        mat.SetFloat("_Exposure", 1.05f);
        mat.SetFloat("_AtmosphereThickness", 0.9f);
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        return mat;
    }

    [MenuItem("Taller/Make Marker Readable")]
    public static void MakeMarkerReadable()
    {
        const string path = "Assets/Resources/Taller/Marker.png";
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;
        importer.isReadable = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = 2048;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();
    }
}
