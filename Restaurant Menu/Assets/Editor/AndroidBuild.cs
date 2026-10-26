using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

public static class AndroidBuild
{
    const string Scene = "Assets/Taller/Scenes/Taller.unity";
    const string Output = "Builds/TallerPC.apk";
    const string ResultFile = "Builds/last-build.txt";

    [MenuItem("Taller/Android/1 Switch Platform")]
    public static void SwitchPlatform()
    {
        var android = NamedBuildTarget.Android;
        PlayerSettings.productName = "Taller PC";
        PlayerSettings.SetApplicationIdentifier(android, "com.tesi.tallerpc");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
        bool ok = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        Debug.Log("Taller Android: switch platform requested, ok=" + ok);
    }

    /// <summary>Starts the build after the current editor tick, so the caller is not blocked; the result lands in Builds/last-build.txt.</summary>
    [MenuItem("Taller/Android/2 Build APK")]
    public static void BuildLater()
    {
        Directory.CreateDirectory("Builds");
        File.WriteAllText(ResultFile, "RUNNING\n");
        EditorApplication.delayCall += Build;
    }

    public static void Build()
    {
        var options = new BuildPlayerOptions
        {
            scenes = new[] { Scene },
            locationPathName = Output,
            target = BuildTarget.Android,
            options = BuildOptions.None,
        };
        var report = BuildPipeline.BuildPlayer(options);
        var s = report.summary;
        var sb = new StringBuilder();
        sb.AppendLine($"{s.result} | {s.totalSize / 1048576f:F1} MB | {s.totalErrors} errors | {s.totalWarnings} warnings | {s.outputPath} | {s.totalTime}");
        foreach (var step in report.steps)
            foreach (var m in step.messages)
                if (m.type == LogType.Error || m.type == LogType.Exception) sb.AppendLine($"[{step.name}] {m.content}");
        File.WriteAllText(ResultFile, sb.ToString());
        Debug.Log("Taller Android build: " + sb.ToString().Split('\n')[0]);
    }
}
