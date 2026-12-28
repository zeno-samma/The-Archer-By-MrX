using System.Linq;
using MrX.Armory;
using MrX.EditorTools;
using MrX.Enemy;
using MrX.Progression;
using MrX.Weapon;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MrX.StageCreator
{
    [InitializeOnLoad]
    public static class StageDifficultyPlaytest
    {
        private const string MainMenuPath = "Assets/The Archer/Scenes/Main Menu.unity";
        private const string OriginalStartSceneKey = "MrX.StageDifficultyTrial.OriginalStartScene";
        private const string TowerTrialKey = "MrX.StageDifficultyTrial.HeavenlyTower";
        private const string WuxingTrialMenu = "Tools/MrX Studio/Play Ngũ Hành Trial";
        private const string WuxingTrialStageId = "0f095cd5-1575-441e-85d1-e6caad5bd666";

        public static bool CanStart => !EditorApplication.isPlayingOrWillChangePlaymode &&
            SceneManager.GetSceneByPath(MainMenuPath).isLoaded;

        static StageDifficultyPlaytest()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        public static void Start(StageData stage, StageDifficulty difficulty, StageDatabase balanceDatabase = null,
            bool copyCurrentProfile = false, int startingRoom = -1, int startingWave = -1)
        {
            if (!CanStart || stage == null || !stage.UsesDifficulties || !StageDifficultyTrial.IsValid(difficulty))
                return;

            var menu = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuPath);
            if (menu == null) return;

            Debug.Log(VerificationSession.Begin(copyCurrentProfile));
            SessionState.SetString(OriginalStartSceneKey, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            SessionState.SetString(StageDifficultyTrial.StageKey, stage.StageId);
            SessionState.SetInt(StageDifficultyTrial.EntryDifficultyKey, (int)difficulty);
            SessionState.SetInt(StageDifficultyTrial.StartingRoomKey, startingRoom);
            SessionState.SetInt(StageDifficultyTrial.StartingWaveKey, startingWave);
            if (balanceDatabase != null)
                SessionState.SetString(StageDifficultyTrial.BalanceDatabaseKey, AssetDatabase.GetAssetPath(balanceDatabase));
            SessionState.EraseBool(StageDifficultyTrial.SeededKey);
            EditorSceneManager.playModeStartScene = menu;
            EditorApplication.EnterPlaymode();
        }

        internal static void StartTower()
        {
            if (!CanStart) return;
            var menu = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuPath);
            if (menu == null) return;

            Debug.Log(VerificationSession.Begin());
            SessionState.SetString(OriginalStartSceneKey, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            SessionState.SetBool(TowerTrialKey, true);
            EditorSceneManager.playModeStartScene = menu;
            EditorApplication.EnterPlaymode();
        }

        [MenuItem(WuxingTrialMenu)]
        private static void StartWuxingTrialFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(StartWuxingTrial);
        public static void StartWuxingTrial()
        {
            if (!CanStart)
            {
                Debug.LogWarning("Open Main Menu in Edit Mode before starting the Ngũ Hành trial.");
                return;
            }

            var database = AssetDatabase.LoadAssetAtPath<StageDatabase>(StageDifficultyTrial.SourceDatabasePath);
            var stage = database == null ? null : System.Array.Find(database.Stages, item => item != null && item.StageId == WuxingTrialStageId);
            if (stage != null && stage.UsesDifficulties)
            {
                for (int roomIndex = 0; roomIndex < stage.RoomsCount; roomIndex++)
                {
                    var waves = stage.GetRoom(roomIndex).Waves;
                    for (int waveIndex = 0; waveIndex < waves.Length; waveIndex++)
                    {
                        var wave = waves[waveIndex];
                        if (!wave.UseWuxingBoss || !wave.EnemySpawns.Exists(spawn => spawn.EnemyType == EnemyType.SkeletonWarrior)) continue;

                        Start(stage, StageDifficulty.Hard, startingRoom: roomIndex, startingWave: waveIndex);
                        return;
                    }
                }
            }

            Debug.LogError("No Ngũ Hành wave with Skeleton Warrior was found in Haunted House.");
        }

        [MenuItem(WuxingTrialMenu, true)]
        private static bool ValidateWuxingTrial() => !EditorApplication.isPlayingOrWillChangePlaymode;

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode)
                SessionState.EraseBool(CampaignPacingSettings.SessionKey);
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(TowerTrialKey, false))
                EditorApplication.update += EquipTowerTrialWeapon;
            if (state == PlayModeStateChange.ExitingPlayMode)
                EditorApplication.update -= EquipTowerTrialWeapon;

            if (state != PlayModeStateChange.EnteredEditMode ||
                (!SessionState.GetBool(TowerTrialKey, false) &&
                 string.IsNullOrEmpty(SessionState.GetString(StageDifficultyTrial.StageKey, "")))) return;

            string previousScene = SessionState.GetString(OriginalStartSceneKey, "");
            EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previousScene)
                ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previousScene);
            SessionState.EraseString(OriginalStartSceneKey);
            SessionState.EraseBool(TowerTrialKey);
            SessionState.EraseString(StageDifficultyTrial.StageKey);
            SessionState.EraseInt(StageDifficultyTrial.EntryDifficultyKey);
            SessionState.EraseInt(StageDifficultyTrial.StartingRoomKey);
            SessionState.EraseInt(StageDifficultyTrial.StartingWaveKey);
            SessionState.EraseBool(StageDifficultyTrial.SeededKey);
            SessionState.EraseString(StageDifficultyTrial.BalanceDatabaseKey);
            Debug.Log(VerificationSession.End());
        }

        private static void EquipTowerTrialWeapon()
        {
            var armory = GameController.ArmoryManager;
            if (armory == null || armory.Bag == null) return;
            EditorApplication.update -= EquipTowerTrialWeapon;
            if (!TryEquipTrialWeapon())
                Debug.LogWarning("Thiên Tầng Tháp: hãy trang bị vũ khí cho hero trong hồ sơ chơi thử.");
        }

        internal static bool TryEquipTrialWeapon()
        {
            var armory = GameController.ArmoryManager;
            if (armory == null || armory.Bag == null) return false;
            if (armory.HasEquippedWeapon) return true;
            var database = (ArmoryDatabase)new SerializedObject(armory).FindProperty("database").objectReferenceValue;
            int level = PlayerProgression.Current.Level;
            var eligible = database.Items.OfType<WeaponData>().Where(weapon =>
                weapon.ItemLevelCount > 0 && weapon.MeetsPlayerLevelRequirement(level) &&
                armory.GetCompatibleWeaponHeroes(weapon).Contains(armory.EquippedHero));
            var starter = eligible.FirstOrDefault(weapon => armory.IsItemUnlocked(weapon)) ?? eligible.FirstOrDefault();
            if (starter == null) return false;
            if (!armory.IsItemUnlocked(starter)) armory.UnlockItem(starter);
            return armory.TrySetItemEquipped(starter.Id, true);
        }
    }
}
