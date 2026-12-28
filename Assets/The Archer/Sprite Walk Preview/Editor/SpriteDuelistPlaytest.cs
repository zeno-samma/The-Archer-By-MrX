using MrX.Enemy;
using MrX.StageCreator;
using UnityEditor;
using UnityEngine;

namespace MrX.EditorTools
{
    [InitializeOnLoad]
    internal static class SpriteDuelistPlaytest
    {
        private const string MenuPath = "Tools/MrX Studio/Enemies/Play Sprite Duelist Trial";
        private const string DefeatTestMenu = "Tools/MrX Studio/Enemies/Set Trial Sprite Duelist to 1 HP";
        private const string DatabasePath =
            "Assets/The Archer/Sprite Walk Preview/Editor/Combat Trial/Sprite Duelist Trial Database.asset";
        private const float TrialArrowRange = 4f;

        private static double startupDeadline;

        static SpriteDuelistPlaytest()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        [MenuItem(MenuPath)]
        private static void PlayFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(Play);
        public static void Play()
        {
            if (!StageDifficultyPlaytest.CanStart)
            {
                Debug.LogWarning("Open Main Menu in Edit Mode to start the Sprite Duelist trial.");
                return;
            }

            if (EnemiesDatabase.LoadTrialDatabase()?.GetEnemy(EnemyType.SpriteDuelist)?.Prefab == null)
            {
                Debug.LogError("Create or Update Sprite Duelist Prefab before starting the trial.");
                return;
            }

            var database = AssetDatabase.LoadAssetAtPath<StageDatabase>(DatabasePath);
            if (database == null || database.StagesAmount != 1 || database.GetStageData(0) == null)
            {
                Debug.LogError("The Sprite Duelist trial requires its single-room stage database.");
                return;
            }

            StageDifficultyPlaytest.Start(database.GetStageData(0), StageDifficulty.Basic, database);
        }

        [MenuItem(DefeatTestMenu)]
        private static void SetTrialEnemyToOneHPFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(SetTrialEnemyToOneHP);
        private static void SetTrialEnemyToOneHP()
        {
            var enemy = GetTrialEnemy();
            if (enemy == null) return;
            enemy.GetComponentInChildren<HealthbarBehavior>(true).Init(1f);
        }

        [MenuItem(DefeatTestMenu, true)]
        private static bool CanSetTrialEnemyToOneHP() => GetTrialEnemy() != null;

        private static EnemyBehavior GetTrialEnemy()
        {
            var room = StageController.Room;
            var player = StageController.Player;
            if (!StageDifficultyTrial.IsActive || SessionState.GetString(StageDifficultyTrial.BalanceDatabaseKey, "") != DatabasePath ||
                room == null || !room.IsLoaded || player == null) return null;

            return room.GetClosestEnemy(player.Position, enemy => enemy is SpriteDuelistEnemyBehavior && enemy.IsAlive);
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode)
            {
                EditorApplication.update -= EnterRoom;
                EditorApplication.update -= SetTrialArrowRange;
            }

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
                Debug.LogWarning("The Sprite Duelist trial did not start automatically. Use Start on the Journey page.");
                return;
            }

            if (!SessionState.GetBool(StageDifficultyTrial.SeededKey, false) ||
                GameController.MainMenuScreenBehavior == null || !StageDifficultyPlaytest.TryEquipTrialWeapon()) return;

            var database = AssetDatabase.LoadAssetAtPath<StageDatabase>(DatabasePath);
            if (database == null || !GameController.TryStartNewRun(database.GetStageData(0))) return;

            EditorApplication.update -= EnterRoom;
            startupDeadline = EditorApplication.timeSinceStartup + 30d;
            EditorApplication.update += SetTrialArrowRange;
        }

        private static void SetTrialArrowRange()
        {
            if (EditorApplication.timeSinceStartup > startupDeadline)
            {
                EditorApplication.update -= SetTrialArrowRange;
                return;
            }

            var player = StageController.Player;
            if (player == null || !player.IsPlaying) return;

            // The player can watch the enemy patrol before stepping close enough to auto-fire.
            player.Stats.ArrowRangeStat.ChangeInitialValue(TrialArrowRange);
            EditorApplication.update -= SetTrialArrowRange;
        }
    }
}
