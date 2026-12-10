using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Builds the PronunciationTest scene. Menu: Tools > Create Pronunciation Test Scene.</summary>
public static class SceneSetup
{
    const string ScenePath = "Assets/Scenes/PronunciationTest.unity";
    const string RunnerPath = "Assets/Scenes/ForestRun.unity";

    [MenuItem("Tools/Create Forest Run Scene")]
    public static void CreateRunnerScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var game = new GameObject("ForestRun");
        game.AddComponent<RunnerGame>();
        new GameObject("Road").AddComponent<RoadGenerator>().transform.SetParent(game.transform, false);

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 35f;
        RenderSettings.fogEndDistance = 120f;
        RenderSettings.fogColor = new Color(0.55f, 0.7f, 0.62f);

        System.IO.Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, RunnerPath);
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(RunnerPath, true),
            new EditorBuildSettingsScene(ScenePath, true),
        };
        AssetDatabase.SaveAssets();
        Debug.Log("Created " + RunnerPath);
    }

    [MenuItem("Tools/Create Pronunciation Test Scene")]
    public static void CreateScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.16f, 0.22f);
        }
        new GameObject("PronunciationTester").AddComponent<PronunciationTester>();

        System.IO.Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        if (EditorBuildSettings.scenes.Length == 0)
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("Created " + ScenePath);
    }
}
