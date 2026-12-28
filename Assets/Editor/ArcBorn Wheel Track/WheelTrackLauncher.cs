using MrX.StageCreator;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MrX.EditorTools
{
    [InitializeOnLoad]
    public static class WheelTrackLauncher
    {
        public const string Menu = "Tools/MrX Studio/Trial/Dấu bánh xe";
        const string Previous = "ArcBorn.WheelTrack.PreviousScene";
        static WheelTrackLauncher()
        {
            EditorApplication.playModeStateChanged += OnStateChanged;
        }

        [MenuItem(Menu, true)]
        static bool CanStart() => StageDifficultyPlaytest.CanStart && !StageDifficultyTrial.IsActive &&
            !SessionState.GetBool(WheelTrackTrial.Request, false);

        [MenuItem(Menu)]
        public static void Play()
        {
            if (!CanStart()) { Debug.LogWarning("Mở Main Menu trong Edit Mode trước khi thử Dấu bánh xe."); return; }
            var menu = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/The Archer/Scenes/Main Menu.unity");
            if (!menu || !AssetDatabase.LoadAssetAtPath<GameObject>(WheelTrackTrial.PrefabPath))
                throw new System.InvalidOperationException("Thiếu Main Menu hoặc prefab Dấu bánh xe.");
            Debug.Log(VerificationSession.Begin(false));
            SessionState.SetString(Previous, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            SessionState.SetBool(WheelTrackTrial.Request, true);
            try
            {
                EditorSceneManager.playModeStartScene = menu;
                EditorApplication.EnterPlaymode();
            }
            catch { CleanUp(); throw; }
        }

        static void OnStateChanged(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(WheelTrackTrial.Request, false)) return;
            if (state == PlayModeStateChange.EnteredEditMode) CleanUp();
        }

        static void CleanUp()
        {
            string path = SessionState.GetString(Previous, "");
            EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            SessionState.EraseString(Previous);
            SessionState.EraseBool(WheelTrackTrial.Request);
            Debug.Log(VerificationSession.End());
        }
    }
}
