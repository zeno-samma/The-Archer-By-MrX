using UnityEngine;

namespace MrX
{
    public enum StageDifficulty
    {
        [InspectorName("Basic · X-1 Cơ bản")] Basic = 0,
        [InspectorName("Intermediate · X-2 Trung bình")] Intermediate = 1,
        [InspectorName("Hard · X-3 Khó")] Hard = 2,
        [InspectorName("Nightmare · Ác Mộng")] Nightmare = 3
    }

    public static class StageDifficultyTrial
    {
#if UNITY_EDITOR
        public const string StageKey = "MrX.StageDifficultyTrial.Stage";
        public const string EntryDifficultyKey = "MrX.StageDifficultyTrial.EntryDifficulty";
        public const string SeededKey = "MrX.StageDifficultyTrial.Seeded";
        public const string BalanceDatabaseKey = "MrX.StageDifficultyTrial.BalanceDatabase";
        public const string StartingRoomKey = "MrX.StageDifficultyTrial.StartingRoom";
        public const string StartingWaveKey = "MrX.StageDifficultyTrial.StartingWave";
        public const string SourceDatabasePath = "Assets/The Archer/Scriptables/Stages/Stage Database.asset";
        public const string ChallengeDatabasePath = "Assets/Stage Balance Playtest/Editor/Content/Challenge Trial Database.asset";

        private static StageDatabase balanceDatabase;

        public static StageData[] GetStageList(StageDatabase source, StageData[] stages)
        {
            if (!IsActive) return stages;
            string path = UnityEditor.SessionState.GetString(BalanceDatabaseKey, "");
            if (string.IsNullOrEmpty(path) || path == SourceDatabasePath ||
                UnityEditor.AssetDatabase.GetAssetPath(source) != SourceDatabasePath) return stages;

            if (balanceDatabase == null || UnityEditor.AssetDatabase.GetAssetPath(balanceDatabase) != path)
                balanceDatabase = UnityEditor.AssetDatabase.LoadAssetAtPath<StageDatabase>(path);
            return balanceDatabase != null && balanceDatabase != source ? balanceDatabase.Stages : stages;
        }

        public static bool TryGetStartingWave(StageData stage, StageDifficulty difficulty, out int roomIndex, out int waveIndex)
        {
            roomIndex = -1;
            waveIndex = -1;
            if (!IsActive || stage == null || stage.StageId != UnityEditor.SessionState.GetString(StageKey, "") ||
                (int)difficulty != UnityEditor.SessionState.GetInt(EntryDifficultyKey, -1)) return false;

            roomIndex = UnityEditor.SessionState.GetInt(StartingRoomKey, -1);
            waveIndex = UnityEditor.SessionState.GetInt(StartingWaveKey, -1);
            if (roomIndex < 0 || roomIndex >= stage.RoomsCount) return false;

            var waves = stage.GetRoom(roomIndex).Waves;
            return waveIndex >= 0 && waveIndex < waves.Length && waves[waveIndex].UseWuxingBoss;
        }
#endif

        public static bool IsActive
        {
            get
            {
#if UNITY_EDITOR
                return UnityEngine.Application.isPlaying &&
                    !string.IsNullOrEmpty(UnityEditor.SessionState.GetString(StageKey, "")) &&
                    !string.IsNullOrEmpty(UnityEditor.SessionState.GetString(Save.SerializationHelper.VerificationDirectoryKey, ""));
#else
                return false;
#endif
            }
        }

        public static bool IsValid(StageDifficulty difficulty) =>
            difficulty >= StageDifficulty.Basic && difficulty <= StageDifficulty.Nightmare;

        public static StageDifficulty GetPreferredDifficulty(StageData stage, StageSave save, StageDifficulty fallback)
        {
#if UNITY_EDITOR
            if (IsActive && stage.StageId == UnityEditor.SessionState.GetString(StageKey, ""))
            {
                var entry = (StageDifficulty)UnityEditor.SessionState.GetInt(EntryDifficultyKey, 0);
                if (stage.CampaignNumber > 0 && save.CanPlayDifficulty(stage, entry)) return entry;
                if (entry == StageDifficulty.Nightmare && save.CanPlayDifficulty(stage, entry)) return entry;
                if (TryGetStartingWave(stage, entry, out _, out _) && save.CanPlayDifficulty(stage, entry)) return entry;
                if (string.IsNullOrEmpty(UnityEditor.SessionState.GetString(BalanceDatabaseKey, ""))) return fallback;
                if (IsValid(entry) && !save.IsDifficultyCompleted(stage, entry)) return entry;
            }
#endif
            return fallback;
        }

        public static int GetInitialStageIndex(StageDatabase database, StageSave save)
        {
#if UNITY_EDITOR
            if (!IsActive) return 0;
            if (UnityEditor.SessionState.GetBool(SeededKey, false))
                return UnityEngine.Mathf.Clamp(save.SelectedStageId, 0, database.StagesAmount - 1);

            UnityEditor.SessionState.SetBool(SeededKey, true);
            if (!string.IsNullOrEmpty(UnityEditor.SessionState.GetString(BalanceDatabaseKey, "")))
            {
                // A copied profile can have a run in progress in the original stage layout.
                GameController.SaveManager.GetSave<ContinuePlayingSave>("Continue Playing").Disable();
                save.ClearTestingData();
            }
            string stageId = UnityEditor.SessionState.GetString(StageKey, "");
            int index = System.Array.FindIndex(database.Stages, stage => stage != null && stage.StageId == stageId);
            var difficulty = (StageDifficulty)UnityEditor.SessionState.GetInt(EntryDifficultyKey, 0);
            if (index >= 0 && CanSeed(database, index, difficulty))
            {
                Seed(database, save, index, difficulty);
                return index;
            }
#endif
            return 0;
        }

#if UNITY_EDITOR
        private static bool CanSeed(StageDatabase database, int index, StageDifficulty difficulty)
        {
            var stage = database.GetStageData(index);
            if (!stage.UsesDifficulties || !IsValid(difficulty)) return false;
            var gate = stage.GetDifficultyUnlock(index);
            if (gate == null) return true;

            var requiredStage = gate.GetRequiredStage(database, index);
            return requiredStage != null && CanSeed(database, System.Array.IndexOf(database.Stages, requiredStage), gate.RequiredDifficulty);
        }

        private static void Seed(StageDatabase database, StageSave save, int index, StageDifficulty entryDifficulty)
        {
            var stage = database.GetStageData(index);
            var gate = stage.GetDifficultyUnlock(index);
            if (gate != null)
            {
                var requiredStage = gate.GetRequiredStage(database, index);
                Seed(database, save, System.Array.IndexOf(database.Stages, requiredStage), gate.RequiredDifficulty);
                save.CompleteDifficulty(requiredStage, gate.RequiredDifficulty);
            }

            save.UnlockStage(stage);
            for (int level = 0; level < (int)entryDifficulty; level++)
                save.CompleteDifficulty(stage, (StageDifficulty)level);
        }
#endif
    }
}
