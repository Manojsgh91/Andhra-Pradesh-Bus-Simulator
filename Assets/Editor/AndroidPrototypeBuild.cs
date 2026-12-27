using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class AndroidPrototypeBuild
{
    public static void Build()
    {
        const string outputDirectory = "Builds/Android";
        const string outputPath = outputDirectory + "/AndhraPradeshBusSimulator.apk";

        Directory.CreateDirectory(outputDirectory);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene("Assets/Scenes/Prototype.unity", true)
        };

        PlayerSettings.companyName = "AP Bus Simulator Studio";
        PlayerSettings.productName = "Andhra Pradesh Bus Simulator";
        PlayerSettings.bundleVersion = "0.1.0";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.apbussimulator.game");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.stripEngineCode = true;

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Prototype.unity" },
            locationPathName = outputPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new System.Exception("Android build failed: " + report.summary.result +
                " | Errors: " + report.summary.totalErrors);

        Debug.Log("Android APK created: " + outputPath +
            " | Size: " + report.summary.totalSize + " bytes");
    }
}
