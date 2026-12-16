using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;
using System.Collections.Generic;

public class Phase1Setup
{
    [MenuItem("Tools/Setup Phase 1")]
    public static void DoSetup()
    {
        AssetDatabase.Refresh();

        string samplePath = "Assets/Scenes/SampleScene.unity";
        if (System.IO.File.Exists(samplePath)) {
            AssetDatabase.RenameAsset(samplePath, "CombatScene");
        }

        string menuPath = GameScenes.MainMenuPath;
        if (!System.IO.File.Exists(menuPath)) {
            EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single), menuPath);
        }

        string mapPath = GameScenes.StageMapPath;
        if (!System.IO.File.Exists(mapPath)) {
            EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single), mapPath);
        }

        string forgePath = GameScenes.ForgePath;
        if (!System.IO.File.Exists(forgePath)) {
            EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single), forgePath);
        }

        List<EditorBuildSettingsScene> newScenes = new List<EditorBuildSettingsScene>();
        newScenes.Add(new EditorBuildSettingsScene(GameScenes.MainMenuPath, true));
        newScenes.Add(new EditorBuildSettingsScene(GameScenes.CombatPath, true));
        newScenes.Add(new EditorBuildSettingsScene(GameScenes.StageMapPath, true));
        newScenes.Add(new EditorBuildSettingsScene(GameScenes.ForgePath, true));

        EditorBuildSettings.scenes = newScenes.ToArray();
        EditorSceneManager.OpenScene(GameScenes.CombatPath);
        Debug.Log("PHASE 1 SETUP COMPLETE");
    }
}
