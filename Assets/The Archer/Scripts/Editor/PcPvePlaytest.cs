using MrX.StageCreator;
using MrX.Weapon;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MrX.EditorTools
{
    [InitializeOnLoad]
    internal static class PcPvePlaytest
    {
        private const string MenuPath = "Tools/MrX Studio/Combat/Play PC PvE Trial";
        private const string MainMenuPath = "Assets/The Archer/Scenes/Main Menu.unity";
        private const string DatabasePath = "Assets/The Archer/Scriptables/Stages/PC PvE Trial/PC PvE Trial Database.asset";
        private const string BowPath = "Assets/The Archer/Scriptables/Armory/Items/Bow.asset";
        private static double startupDeadline;

        static PcPvePlaytest() => EditorApplication.playModeStateChanged += OnPlayModeStateChanged;

        [MenuItem(MenuPath, true)]
        private static bool CanPlay() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(MenuPath)]
        private static void PlayFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(Play);
        public static void Play()
        {
            if (!StageDifficultyPlaytest.CanStart)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Single);
            }

            var database = AssetDatabase.LoadAssetAtPath<StageDatabase>(DatabasePath);
            var stage = database != null && database.StagesAmount == 1 ? database.GetStageData(0) : null;
            if (stage == null || stage.PcCombatProfile == null)
            {
                Debug.LogError("The PC PvE trial requires its one-room stage database and combat profile.");
                return;
            }

            try
            {
                stage.PcCombatProfile.CreateCombat();
            }
            catch (System.Exception error)
            {
                Debug.LogError($"The PC PvE trial has invalid source data. {error.Message}", stage);
                return;
            }

            StageDifficultyPlaytest.Start(stage, StageDifficulty.Basic, database);
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode) EditorApplication.update -= EnterRoom;
            if (state != PlayModeStateChange.EnteredPlayMode ||
                SessionState.GetString(StageDifficultyTrial.BalanceDatabaseKey, "") != DatabasePath) return;

            startupDeadline = EditorApplication.timeSinceStartup + 30d;
            EditorApplication.update += EnterRoom;
        }

        private static void EnterRoom()
        {
            if (EditorApplication.timeSinceStartup > startupDeadline)
            {
                EditorApplication.update -= EnterRoom;
                Debug.LogError("The PC PvE trial did not finish initializing Main Menu.");
                return;
            }

            if (!StageDifficultyTrial.IsActive || !SessionState.GetBool(StageDifficultyTrial.SeededKey, false) ||
                GameController.MainMenuScreenBehavior == null || GameController.ArmoryManager == null) return;

            EditorApplication.update -= EnterRoom;
            var database = AssetDatabase.LoadAssetAtPath<StageDatabase>(DatabasePath);
            var bow = AssetDatabase.LoadAssetAtPath<WeaponData>(BowPath);
            if (database == null || bow == null)
            {
                Debug.LogError("The PC PvE trial requires its stage and the Signature Bow.");
                return;
            }

            var armory = GameController.ArmoryManager;
            armory.UnlockItem(bow);
            armory.TrySetItemEquipped(bow.Id, true);
            if (!armory.HasEquippedWeapon || !GameController.TryStartNewRun(database.GetStageData(0)))
                Debug.LogError("The PC PvE trial could not start with its isolated profile.");
        }
    }
}
