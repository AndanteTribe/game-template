using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GameTemplate.RootNamespace.Editor;

internal static class EditorInitializer
{
    [InitializeOnLoadMethod]
    private static void Initialize()
    {
        // Resolve the start scene just before Play Mode to reflect scene order and Build Profile changes.
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.ExitingEditMode)
        {
            return;
        }

        // Place the System scene first among enabled build scenes (index: 0).
        var paths = EditorBuildSettingsScene.GetActiveSceneList(EditorBuildSettings.scenes);
        var scene = paths.Length == 0 ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(paths[0]);
        EditorSceneManager.playModeStartScene = scene;

        if (scene == null)
        {
            Debug.LogWarning("No scene found at build index 0. Add the System scene as the first enabled build scene.");
        }
    }
}