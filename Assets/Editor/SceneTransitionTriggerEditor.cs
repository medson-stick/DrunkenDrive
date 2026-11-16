using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(SceneTransitionTrigger))]
public class SceneTransitionTriggerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        SerializedProperty sceneName = serializedObject.FindProperty("targetSceneName");
        SceneAsset currentAsset = FindSceneAsset(sceneName.stringValue);

        EditorGUI.BeginChangeCheck();
        SceneAsset draggedAsset = (SceneAsset)EditorGUILayout.ObjectField(
            new GUIContent("Target Scene", "Drag the scene asset to transition to."),
            currentAsset,
            typeof(SceneAsset),
            false);

        if (EditorGUI.EndChangeCheck() && draggedAsset != null)
        {
            sceneName.stringValue = draggedAsset.name;
        }

        serializedObject.ApplyModifiedProperties();
    }

    private static SceneAsset FindSceneAsset(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            return null;
        }

        string[] sceneGuids = AssetDatabase.FindAssets("t:Scene");
        foreach (string sceneGuid in sceneGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(sceneGuid);
            if (System.IO.Path.GetFileNameWithoutExtension(path) == sceneName)
            {
                return AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            }
        }

        return null;
    }
}
