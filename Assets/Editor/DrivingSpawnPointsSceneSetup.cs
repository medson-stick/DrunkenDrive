using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class DrivingSpawnPointsSceneSetup
{
    private const string DrivingScenePath = "Assets/Scenes/DrivingScene.unity";
    private const string SpawnPointsName = "Driving Spawn Points";

    static DrivingSpawnPointsSceneSetup()
    {
        EditorSceneManager.sceneOpened -= OnSceneOpened;
        EditorSceneManager.sceneOpened += OnSceneOpened;
        EditorApplication.delayCall += EnsureForLoadedScenes;
    }

    [MenuItem("Tools/DrunkenDrive/Add Driving Spawn Points")]
    private static void AddSpawnPointsMenu()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != DrivingScenePath)
        {
            Debug.LogWarning("Open the DrivingScene before adding spawn points.");
            return;
        }

        EnsureForScene(scene);
    }

    private static void OnSceneOpened(Scene scene, OpenSceneMode mode)
    {
        EnsureForScene(scene);
    }

    private static void EnsureForLoadedScenes()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        int count = SceneManager.loadedSceneCount;
        for (int i = 0; i < count; i++)
        {
            EnsureForScene(EditorSceneManager.GetSceneAt(i));
        }
    }

    private static void EnsureForScene(Scene scene)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode
            || !scene.IsValid()
            || !string.Equals(scene.path, DrivingScenePath, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        foreach (DrivingSceneSpawnConfig config in UnityEngine.Object.FindObjectsByType<DrivingSceneSpawnConfig>(
                     FindObjectsInactive.Include))
        {
            if (config != null && config.gameObject.scene == scene)
            {
                return;
            }
        }

        GameObject host = new GameObject(SpawnPointsName);
        host.AddComponent<DrivingSceneSpawnConfig>();

        Undo.RegisterCreatedObjectUndo(host, "Add Driving Spawn Points");
        EditorSceneManager.MarkSceneDirty(scene);

        Selection.activeGameObject = host;
        EditorGUIUtility.PingObject(host);
    }
}
