using GridPuzzle;
using GridPuzzle.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildScene
{
    public static string All()
    {
        var lib = StageBakerWindow.Bake(500, 1);

        const string oldPath = "Assets/Scenes/SampleScene.unity", path = "Assets/Scenes/Game.unity";
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null && AssetDatabase.LoadAssetAtPath<SceneAsset>(oldPath) != null)
        {
            var err = AssetDatabase.MoveAsset(oldPath, path);
            if (!string.IsNullOrEmpty(err)) return "move failed: " + err;
        }
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

        foreach (var go in scene.GetRootGameObjects())
            if (go.name == "Game") Object.DestroyImmediate(go);

        var cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Page;
        }

        var game = new GameObject("Game");
        var gc = game.AddComponent<GameController>();
        var so = new SerializedObject(gc);
        so.FindProperty("library").objectReferenceValue = lib;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };

        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.allowedAutorotateToLandscapeLeft = false;
        PlayerSettings.allowedAutorotateToLandscapeRight = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        AssetDatabase.SaveAssets();
        return $"scene saved, {lib.Stages.Count} stages";
    }
}
