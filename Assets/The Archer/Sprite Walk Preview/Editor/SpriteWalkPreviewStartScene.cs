using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace MrX.SpritePreview.Editor
{
    [InitializeOnLoad]
    internal static class SpriteWalkPreviewStartScene
    {
        static SpriteWalkPreviewStartScene()
        {
            EditorSceneManager.activeSceneChangedInEditMode += OnSceneChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.delayCall += SelectPreviewScene;
        }

        private static void OnSceneChanged(Scene previous, Scene current)
        {
            if (current.path == SpriteWalkPreviewAuthoring.ScenePath)
                EditorApplication.delayCall += SelectPreviewScene;
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode) SelectPreviewScene();
        }

        private static void SelectPreviewScene()
        {
            if (SceneManager.GetActiveScene().path == SpriteWalkPreviewAuthoring.ScenePath)
                EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(SpriteWalkPreviewAuthoring.ScenePath);
        }
    }
}
