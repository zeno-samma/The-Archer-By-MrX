using MrX.Enemy;
using MrX.StageCreator;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MrX.EditorTools
{
    [InitializeOnLoad]
    internal static class SphinxGuardianPlaytest
    {
        private const string PlayMenu = "Tools/MrX Studio/Enemies/Play Sphinx Guardian Trial";
        private const string Play2DMenu = "Tools/MrX Studio/Enemies/Play Sphinx 2D Run Trial";
        private const string DefeatMenu = "Tools/MrX Studio/Enemies/Set Trial Sphinx Guardian to 1 HP";
        private const string MainMenuPath = "Assets/The Archer/Scenes/Main Menu.unity";
        private const string DatabasePath =
            "Assets/The Archer/Sprite Walk Preview/Editor/Combat Trial/Sphinx Guardian Trial Database.asset";

        private static double startupDeadline;

        static SphinxGuardianPlaytest()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        [MenuItem(PlayMenu)]
        private static void PlayFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(Play);
        public static void Play() => Play2D();

        [MenuItem(PlayMenu, true)]
        private static bool CanPlay() => CanPlay2D();

        [MenuItem(Play2DMenu)]
        private static void Play2DFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(Play2D);
        private static void Play2D()
        {
            if (!CanPlay2D()) return;
            if (!StageDifficultyPlaytest.CanStart)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Single);
            }

            StartTrial();
        }

        [MenuItem(Play2DMenu, true)]
        private static bool CanPlay2D() => !EditorApplication.isPlayingOrWillChangePlaymode;

        private static void StartTrial()
        {
            if (!StageDifficultyPlaytest.CanStart)
            {
                Debug.LogWarning("Open Main Menu in Edit Mode to start the Sphinx Guardian trial.");
                return;
            }

            var boss = EnemiesDatabase.LoadTrialDatabase()?.GetEnemy(EnemyType.SphinxGuardian);
            if (boss == null || !boss.IsBoss || boss.Prefab == null)
            {
                Debug.LogError("Create or Update Sphinx Guardian Prefab before starting the trial.");
                return;
            }

            var database = AssetDatabase.LoadAssetAtPath<StageDatabase>(DatabasePath);
            if (database == null || database.StagesAmount != 1 || database.GetStageData(0) == null)
            {
                Debug.LogError("The Sphinx Guardian trial requires its single-room stage database.");
                return;
            }

            StageDifficultyPlaytest.Start(database.GetStageData(0), StageDifficulty.Basic, database);
        }

        [MenuItem(DefeatMenu)]
        private static void SetBossToOneHPFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(SetBossToOneHP);
        private static void SetBossToOneHP()
        {
            var bar = FindTrialBossHealthbar();
            if (bar != null) bar.Init(1f);
        }

        [MenuItem(DefeatMenu, true)]
        private static bool CanSetBossToOneHP() => FindTrialBossHealthbar() != null;

        private static HealthbarBehavior FindTrialBossHealthbar()
        {
            var room = StageController.Room;
            var player = StageController.Player;
            if (!StageDifficultyTrial.IsActive ||
                SessionState.GetString(StageDifficultyTrial.BalanceDatabaseKey, "") != DatabasePath ||
                room == null || !room.IsLoaded || player == null) return null;

            var boss = room.GetClosestEnemy(player.Position,
                enemy => enemy.IsAlive && enemy.Data?.EnemyType == EnemyType.SphinxGuardian);
            return boss != null ? boss.GetComponentInChildren<HealthbarBehavior>(true) : null;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode)
                EditorApplication.update -= EnterRoom;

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
                Debug.LogWarning("The Sphinx Guardian trial did not start automatically. Use Start on the Journey page.");
                return;
            }

            if (!SessionState.GetBool(StageDifficultyTrial.SeededKey, false) ||
                GameController.MainMenuScreenBehavior == null || !StageDifficultyPlaytest.TryEquipTrialWeapon()) return;

            var database = AssetDatabase.LoadAssetAtPath<StageDatabase>(DatabasePath);
            if (database != null && GameController.TryStartNewRun(database.GetStageData(0)))
                EditorApplication.update -= EnterRoom;
        }
    }
}
