using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Batch-mode development APK build (debug-signed) to verify the Android pipeline.</summary>
static class BuildCheck
{
    public static void Run()
    {
        EditorUserBuildSettings.buildAppBundle = false;
        bool customKeystore = PlayerSettings.Android.useCustomKeystore;
        PlayerSettings.Android.useCustomKeystore = false;

        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = System.Array.ConvertAll(EditorBuildSettings.scenes, s => s.path),
            locationPathName = "Builds/juggle-dev.apk",
            target = BuildTarget.Android,
            options = BuildOptions.Development
        });

        PlayerSettings.Android.useCustomKeystore = customKeystore;
        AssetDatabase.SaveAssets();
        Debug.Log($"[BuildCheck] {report.summary.result} size={report.summary.totalSize} errors={report.summary.totalErrors}");
        EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
