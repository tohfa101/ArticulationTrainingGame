using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Fills the Forest Run animal list with the animal models in this project.
/// Menu: Tools > Forest Run > Use My Animal Models. Running it again rebuilds the list.
/// </summary>
public static class AnimalModelsSetup
{
    const string RunnerScene = "Assets/Scenes/ForestRun.unity";

    // word, model (prefab or model file), clip file, clip name, run state, run parameters, speed, height, turn, material override
    // Animals with neither a clip, a state nor parameters gallop with a simple bounce.
    static readonly (string word, string model, string clipFile, string clip, string state, string parameters, float speed, float height, float turn, string material)[] Models =
    {
        ("tiger", "Assets/Tiger/run.fbx", "Assets/Tiger/run.fbx", "run", null, null, 1f, 1.2f, 180f, "Assets/Tiger/Materials/texture.mat"),
        ("cat", "Assets/Cartoon Cat/fbx/cat_Walk.fbx", "Assets/Cartoon Cat/fbx/cat_Walk.fbx", "Walk", null, null, 1.6f, 0.8f, 180f, "Assets/Cartoon Cat/fbx/Materials/cat.mat"),
        ("deer", "Assets/ithappy/Animals_FREE/Prefabs/Deer_001.prefab", "Assets/ithappy/Animals_FREE/Meshes/Deer_001.fbx", "Deer_001_run", null, "Vert=1,State=1", 1f, 1.8f, 180f, null),
        ("dog", "Assets/ithappy/Animals_FREE/Prefabs/Dog_001.prefab", "Assets/ithappy/Animals_FREE/Meshes/Dog_001.fbx", "Dog_001_run", null, "Vert=1,State=1", 1f, 0.9f, 180f, null),
        ("horse", "Assets/ithappy/Animals_FREE/Prefabs/Horse_001.prefab", "Assets/ithappy/Animals_FREE/Meshes/Horse_001.fbx", "Horse_001_run", null, "Vert=1,State=1", 1f, 2.0f, 180f, null),
        ("kitten", "Assets/ithappy/Animals_FREE/Prefabs/Kitty_001.prefab", "Assets/ithappy/Animals_FREE/Meshes/Kitty_001.fbx", "Kitty_001_run", null, "Vert=1,State=1", 1f, 0.6f, 180f, null),
        ("chicken", "Assets/ithappy/Animals_FREE/Prefabs/Chicken_001.prefab", "Assets/ithappy/Animals_FREE/Meshes/Chicken_001.fbx", "Chicken_002_run", null, "Vert=1,State=1", 1f, 0.7f, 180f, null),
        ("penguin", "Assets/ithappy/Animals_FREE/Prefabs/Pinguin_001.prefab", "Assets/ithappy/Animals_FREE/Meshes/Pinguin_001.fbx", "Pinguin_001_run", null, "Vert=1,State=1", 1f, 1.0f, 180f, null),
        ("monkey", "Assets/Quirky Series Ultimate/FREE/Prefabs/Colobus.prefab", null, null, "Run", null, 1f, 1.0f, 180f, null),
        ("gecko", "Assets/Quirky Series Ultimate/FREE/Prefabs/Gecko.prefab", null, null, "Run", null, 1f, 0.6f, 180f, null),
        ("muskrat", "Assets/Quirky Series Ultimate/FREE/Prefabs/Muskrat.prefab", null, null, "Run", null, 1f, 0.7f, 180f, null),
        ("sparrow", "Assets/Quirky Series Ultimate/FREE/Prefabs/Sparrow.prefab", null, null, "Run", null, 1f, 0.6f, 180f, null),
        ("snake", "Assets/Quirky Series Ultimate/FREE/Prefabs/Taipan.prefab", null, null, "Run", null, 1f, 0.6f, 180f, null),
        ("fox", "Assets/Animals/Fox/Fox.prefab", null, null, null, null, 1f, 0.9f, 0f, null),
        ("bear", "Assets/Animals/Bear/Bear.prefab", null, null, null, null, 1f, 1.6f, 0f, null),
        ("boar", "Assets/Animals/Boar/Boar.prefab", null, null, null, null, 1f, 1.0f, 180f, null),
        ("rabbit", "Assets/Animals/Hare/Hare.prefab", null, null, null, null, 1f, 0.8f, 180f, null),
        ("squirrel", "Assets/Animals/Squirrel/Squirrel.prefab", null, null, null, null, 1f, 0.7f, 180f, null),
        ("wolf", "Assets/Animals/Wolf/Wolf.prefab", null, null, null, null, 1f, 1.1f, 180f, null),
    };

    [MenuItem("Tools/Forest Run/Use My Animal Models")]
    public static void Apply()
    {
        if (Object.FindAnyObjectByType<RunnerGame>() == null) EditorSceneManager.OpenScene(RunnerScene);
        var game = Object.FindAnyObjectByType<RunnerGame>();
        if (game == null) { Debug.LogError("Open the ForestRun scene first."); return; }
        Undo.RecordObject(game, "Use My Animal Models");

        var old = game.animals ?? new List<RunnerGame.AnimalEntry>();
        var list = new List<RunnerGame.AnimalEntry>();
        foreach (var m in Models)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(m.model);
            if (prefab == null) { Debug.LogWarning("Not found, skipped: " + m.model); continue; }
            AnimationClip clip = null;
            if (m.clipFile != null)
                clip = AssetDatabase.LoadAllAssetsAtPath(m.clipFile).OfType<AnimationClip>().FirstOrDefault(c => c.name == m.clip);
            FixPinkMaterials(prefab);
            list.Add(new RunnerGame.AnimalEntry
            {
                word = m.word, prefab = prefab, runClip = clip, runState = m.state, runParameters = m.parameters, runAnimationSpeed = m.speed,
                height = m.height, turn = m.turn, autoSize = true, enabled = true,
                materialOverride = m.material != null ? AssetDatabase.LoadAssetAtPath<Material>(m.material) : null,
            });
        }

        // Words without a model are dropped. Keep any other animals that do have a model.
        foreach (var e in old)
            if (e != null && e.prefab != null && !list.Any(n => n.word == e.word)) list.Add(e);

        game.animals = list;
        game.minimumAnimalHeight = 2.3f;
        game.animalSizeMultiplier = 1.5f;
        EditorUtility.SetDirty(game);
        EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
        EditorSceneManager.SaveScene(game.gameObject.scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"Forest Run: {list.Count(e => e.enabled)} animals with models are now in the game.");
    }

    // Some packs ship materials for a different render pipeline; they show bright pink here.
    // Switch those to the Standard shader and keep their texture and colour.
    static void FixPinkMaterials(GameObject prefab)
    {
        var standard = Shader.Find("Standard");
        foreach (var r in prefab.GetComponentsInChildren<Renderer>(true))
            foreach (var mat in r.sharedMaterials)
            {
                if (mat == null || (mat.shader != null && mat.shader.isSupported && mat.shader.name != "Hidden/InternalErrorShader"))
                    continue;
                Texture tex = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : null;
                if (tex == null && mat.HasProperty("_MainTex")) tex = mat.GetTexture("_MainTex");
                Color col = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : Color.white;
                mat.shader = standard;
                if (tex != null) mat.mainTexture = tex;
                mat.color = col;
                mat.SetFloat("_Glossiness", 0.2f);
                EditorUtility.SetDirty(mat);
                Debug.Log("Fixed pink material: " + AssetDatabase.GetAssetPath(mat));
            }
    }
}
