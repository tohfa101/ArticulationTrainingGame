using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menu: Tools > Forest Run > Use Unity-chan and Pumpkin King.
/// Makes Unity-chan the player (run, jump, and a sad "lose" pose and face) and the Pumpkin King the chaser,
/// and sets the camera so the chaser, the player and the animals ahead are all in view.
/// </summary>
public static class CharactersSetup
{
    const string RunnerScene = "Assets/Scenes/ForestRun.unity";
    const string Anim = "Assets/unity-chan!/Unity-chan! Model/Art/Animations/";
    const string Face = Anim + "FaceAnimation/";
    const string PlayerPrefab = "Assets/unity-chan!/Unity-chan! Model/Prefabs/unitychan_dynamic.prefab";
    const string PlayerPrefabFallback = "Assets/unity-chan!/Unity-chan! Model/Prefabs/unitychan.prefab";
    const string ChaserModel = "Assets/True_Horror/True_Pumpkin/pumpkin_king.fbx";
    const string ChaserController = "Assets/True_Horror/True_Pumpkin/Demo Animations.controller";
    const string ControllerPath = "Assets/ForestRunArt/RunnerPlayer.controller";

    [MenuItem("Tools/Forest Run/Use Unity-chan and Pumpkin King")]
    public static void Apply()
    {
        if (Object.FindAnyObjectByType<RunnerGame>() == null) EditorSceneManager.OpenScene(RunnerScene);
        var game = Object.FindAnyObjectByType<RunnerGame>();
        if (game == null) { Debug.LogError("Open the ForestRun scene first."); return; }

        var player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefab) ??
                     AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabFallback);
        var chaser = AssetDatabase.LoadAssetAtPath<GameObject>(ChaserModel);
        if (player == null || chaser == null) { Debug.LogError("Unity-chan or the Pumpkin King wasn't found."); return; }

        Undo.RecordObject(game, "Use Unity-chan and Pumpkin King");
        game.playerModelPrefab = player;
        game.playerAnimator = BuildPlayerController();
        game.playerHeight = 1.9f;
        game.chaserPrefab = chaser;
        game.chaserAnimator = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ChaserController);
        game.chaserRunState = "run";
        game.chaserCatchState = "grab";
        game.chaserIdleState = "idle";
        game.chaserMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/True_Horror/True_Pumpkin/Materials/shirt_mat.mat");
        game.chaserHeight = 3.6f;
        game.chaserDistance = 5f;
        // Camera behind and to one side, a little above: the Pumpkin King behind her, the animals ahead.
        game.cameraHeight = 7.5f;
        game.cameraDistance = 12f;
        game.cameraSide = 3.5f;
        game.cameraLookAhead = 10f;

        EditorUtility.SetDirty(game);
        EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
        EditorSceneManager.SaveScene(game.gameObject.scene);
        Debug.Log("Forest Run: Unity-chan is the player and the Pumpkin King is chasing her.");
    }

    static AnimationClip Clip(string file)
    {
        string path = file.EndsWith(".anim") ? Face + file : Anim + "unitychan_" + file + ".fbx";
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
    }

    // Body: Idle, Run, Jump, Lose. Face: Normal, Sad. Uses the triggers Run and Jump and the bool Dead,
    // which PlayerRunner sets.
    static AnimatorController BuildPlayerController()
    {
        AssetDatabase.DeleteAsset(ControllerPath);
        var c = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        c.AddParameter("Run", AnimatorControllerParameterType.Trigger);
        c.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
        c.AddParameter("Dead", AnimatorControllerParameterType.Bool);

        var body = c.layers[0].stateMachine;
        var idle = body.AddState("Idle"); idle.motion = Clip("WAIT00");
        var run = body.AddState("Run"); run.motion = Clip("RUN00_F");
        var jump = body.AddState("Jump"); jump.motion = Clip("JUMP00"); jump.speed = 2.2f; // fits the 0.8 s jump
        var lose = body.AddState("Lose"); lose.motion = Clip("LOSE00");
        body.defaultState = idle;

        var t = idle.AddTransition(run); t.AddCondition(AnimatorConditionMode.If, 0, "Run"); t.duration = 0.15f; t.hasExitTime = false;
        t = run.AddTransition(jump); t.AddCondition(AnimatorConditionMode.If, 0, "Jump"); t.duration = 0.08f; t.hasExitTime = false;
        t = jump.AddTransition(run); t.AddCondition(AnimatorConditionMode.If, 0, "Run"); t.duration = 0.15f; t.hasExitTime = false;
        t = body.AddAnyStateTransition(lose); t.AddCondition(AnimatorConditionMode.If, 0, "Dead");
        t.duration = 0.25f; t.hasExitTime = false; t.canTransitionToSelf = false;
        t = lose.AddTransition(idle); t.AddCondition(AnimatorConditionMode.IfNot, 0, "Dead"); t.duration = 0.1f; t.hasExitTime = false;

        c.AddLayer("Face");
        var layers = c.layers;
        layers[1].defaultWeight = 1f;
        layers[1].blendingMode = AnimatorLayerBlendingMode.Override;
        var face = layers[1].stateMachine;
        var normal = face.AddState("Normal"); normal.motion = Clip("default@unitychan.anim");
        var sad = face.AddState("Sad"); sad.motion = Clip("ASHAMED.anim");
        face.defaultState = normal;
        t = normal.AddTransition(sad); t.AddCondition(AnimatorConditionMode.If, 0, "Dead"); t.duration = 0.3f; t.hasExitTime = false;
        t = sad.AddTransition(normal); t.AddCondition(AnimatorConditionMode.IfNot, 0, "Dead"); t.duration = 0.1f; t.hasExitTime = false;
        c.layers = layers;

        AssetDatabase.SaveAssets();
        return c;
    }
}
