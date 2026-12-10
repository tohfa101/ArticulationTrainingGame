using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Tools > Forest Run > Build for Web: builds the game into web/site, ready for Azure Static Web Apps
/// (web/api holds the small token service that keeps the Azure key off the web page).
/// </summary>
public static class WebBuild
{
    const string Output = "web/site";

    [MenuItem("Tools/Forest Run/Build for Web")]
    public static void Build()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL &&
            !EditorUtility.DisplayDialog("Build for Web",
                "This switches the project to the Web platform first, which re-imports the assets and can take a while. " +
                "The game still plays the same in the editor afterwards.", "Build", "Cancel"))
            return;
        Run();
    }

    // Also used from the command line: -executeMethod WebBuild.Run
    public static void Run()
    {
        PlayerSettings.productName = "Articulation Training Game";
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true; // works on any web host
        PlayerSettings.WebGL.dataCaching = true;

        var maxTexture = EditorUserBuildSettings.overrideMaxTextureSize;
        EditorUserBuildSettings.overrideMaxTextureSize = 1024; // smaller download; plenty for this camera
        try
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/ForestRun.unity" },
                locationPathName = Output,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError("Web build failed: " + report.summary.result);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }
            File.Copy("web/staticwebapp.config.json", Path.Combine(Output, "staticwebapp.config.json"), true);
            Debug.Log($"Forest Run: web build ready in {Path.GetFullPath(Output)} ({report.summary.totalSize / (1024 * 1024)} MB). " +
                      "Commit and push it to publish.");
            if (!Application.isBatchMode) EditorUtility.RevealInFinder(Output);
        }
        finally
        {
            EditorUserBuildSettings.overrideMaxTextureSize = maxTexture;
        }
    }
}
