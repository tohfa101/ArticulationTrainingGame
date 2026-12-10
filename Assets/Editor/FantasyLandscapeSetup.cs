using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Fills the Forest Run scenery slots with the "Fantasy Landscape" pack (Assets/FantasyEnvironments).
/// Menu: Tools > Forest Run > Use Fantasy Landscape Pack. Safe to run again; it replaces the scenery settings.
/// </summary>
public static class FantasyLandscapeSetup
{
    const string Pack = "Assets/FantasyEnvironments/Environments";
    const string ArtFolder = "Assets/ForestRunArt";
    const string RunnerScene = "Assets/Scenes/ForestRun.unity";

    [MenuItem("Tools/Forest Run/Use Fantasy Landscape Pack")]
    public static void Apply()
    {
        if (!AssetDatabase.IsValidFolder(Pack))
        {
            EditorUtility.DisplayDialog("Forest Run", "Couldn't find the Fantasy Landscape pack at " + Pack, "OK");
            return;
        }

        if (Object.FindAnyObjectByType<RoadGenerator>() == null)
            EditorSceneManager.OpenScene(RunnerScene);

        var road = Object.FindAnyObjectByType<RoadGenerator>();
        var game = Object.FindAnyObjectByType<RunnerGame>();
        if (road == null || game == null)
        {
            Debug.LogError("Open the ForestRun scene first.");
            return;
        }

        Undo.RecordObjects(new Object[] { road, game }, "Use Fantasy Landscape Pack");

        // Ground and road surfaces from the pack's terrain textures.
        road.roadSegmentPrefab = null;
        road.groundMaterial = SurfaceMaterial("ForestGround", Pack + "/Textures/ground_grass.png");
        road.roadMaterial = SurfaceMaterial("ForestRoad", Pack + "/Textures/ground_road.png");
        road.textureTileSize = 5f;
        road.groundWidth = 200f;

        string trees = Pack + "/Ambient-Occlusion-Trees/Prefabs";
        string props = Pack + "/Prefabs";
        road.propLayers = new List<RoadGenerator.PropLayer>
        {
            Layer("Trees", 5f, 6f, 45f, 0.55f, 1.0f,
                  Prefabs(trees, "Birch_tree", "Deciduous_tree1", "Deciduous_tree2", "Deciduous_tree3", "Deciduous_tree4",
                          "Oak_tree", "Pine_tree", "Willow_tree")),
            Layer("Big rocks", 0.3f, 14f, 45f, 0.5f, 0.9f, Prefabs(props, "Rock1", "Rock2", "Rock3")),
            Layer("Stones and stumps", 1f, 2f, 20f, 0.6f, 1.0f,
                  Prefabs(props, "Stone1", "Stone2", "Stone3").Concat(Prefabs(trees, "Deciduous_tree_stump", "Pine_stump")).ToList()),
            Layer("Bushes and ferns", 7f, 0.5f, 18f, 0.8f, 1.4f,
                  Prefabs(props, "Bush1", "Fern1", "Fern2", "Fern3", "Plant1", "Plant2", "Plant3", "Plant4", "Plant5")),
            Layer("Flowers and grass", 8f, 0.3f, 12f, 0.8f, 1.2f,
                  Prefabs(props, "Flower", "Grass", "Sunflower", "Rye")),
            Layer("Mushrooms", 2f, 0.3f, 8f, 1.0f, 1.6f, Prefabs(props, "Mushroom")),
        };

        // The pack has no sky of its own; its demo uses Unity's default sky with light blue fog.
        game.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
        game.skyColor = new Color(0.62f, 0.76f, 0.88f);
        game.fog = true;
        game.fogColor = new Color(0.70f, 0.80f, 0.88f);
        game.fogStart = 40f;
        game.fogEnd = 140f;
        game.ambientLight = new Color(0.55f, 0.58f, 0.62f);

        EditorUtility.SetDirty(road);
        EditorUtility.SetDirty(game);
        EditorSceneManager.MarkSceneDirty(road.gameObject.scene);
        EditorSceneManager.SaveScene(road.gameObject.scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"Forest Run now uses the Fantasy Landscape pack ({road.propLayers.Sum(l => l.prefabs.Count)} props).");
    }

    static RoadGenerator.PropLayer Layer(string name, float perSide, float min, float max, float sMin, float sMax,
                                         List<GameObject> prefabs)
    {
        if (prefabs.Count == 0) Debug.LogWarning("No prefabs found for " + name);
        return new RoadGenerator.PropLayer
        {
            name = name, prefabs = prefabs, perSidePerSegment = perSide,
            minDistanceFromRoad = min, maxDistanceFromRoad = max, scale = new Vector2(sMin, sMax)
        };
    }

    // Prefabs in a folder whose names start with any of the given prefixes.
    static List<GameObject> Prefabs(string folder, params string[] prefixes)
    {
        return AssetDatabase.FindAssets("t:Prefab", new[] { folder })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => prefixes.Any(x => Path.GetFileNameWithoutExtension(p).StartsWith(x)))
            .OrderBy(p => p)
            .Select(AssetDatabase.LoadAssetAtPath<GameObject>)
            .Where(g => g != null)
            .ToList();
    }

    static Material SurfaceMaterial(string name, string texturePath)
    {
        if (!AssetDatabase.IsValidFolder(ArtFolder)) AssetDatabase.CreateFolder("Assets", "ForestRunArt");
        string path = ArtFolder + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        mat.SetFloat("_Glossiness", 0.05f);
        EditorUtility.SetDirty(mat);
        return mat;
    }
}
