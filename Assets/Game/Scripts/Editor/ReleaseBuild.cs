using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Builds the signed app bundle for Google Play. Enter the two keystore passwords first in
/// Project Settings > Player > Publishing Settings; Unity forgets them when it closes.
/// </summary>
static class ReleaseBuild
{
    [MenuItem("Juggle/Build for Google Play")]
    static void Run()
    {
        if (string.IsNullOrEmpty(PlayerSettings.Android.keystorePass) || string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
        {
            EditorUtility.DisplayDialog("Keystore passwords needed",
                "Enter both passwords in Project Settings > Player > Publishing Settings, then run this again.", "OK");
            SettingsService.OpenProjectSettings("Project/Player");
            return;
        }

        PlayerSettings.Android.useCustomKeystore = true;
        string path = Build();
        if (path != null) EditorUtility.RevealInFinder(path);
    }

    /// <summary>Returns the bundle's path, or null if the build failed.</summary>
    public static string Build()
    {
        string path = $"Builds/juggle-{PlayerSettings.bundleVersion}-{PlayerSettings.Android.bundleVersionCode}.aab";
        bool bundle = EditorUserBuildSettings.buildAppBundle;
        EditorUserBuildSettings.buildAppBundle = true;
        try
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = System.Array.ConvertAll(EditorBuildSettings.scenes, s => s.path),
                locationPathName = path,
                target = BuildTarget.Android,
                options = BuildOptions.CleanBuildCache
            });
            Debug.Log($"[ReleaseBuild] {report.summary.result}: {path}");
            return report.summary.result == BuildResult.Succeeded ? path : null;
        }
        finally { EditorUserBuildSettings.buildAppBundle = bundle; }
    }
}
