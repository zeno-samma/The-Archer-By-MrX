using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace MrX.EditorTools
{
    public static class ChestCheckpointVerification
    {
        private const BindingFlags InstanceMembers = BindingFlags.Instance | BindingFlags.NonPublic;

        [MenuItem("Tools/MrX Studio/Save/Run Chest Checkpoint Checks")]
        private static void RunChecksFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(RunChecks);
        public static void RunChecks() => Debug.Log(Verify());

        public static string Verify()
        {
            int checks = 0;

            void Check(bool condition, string description)
            {
                if (!condition) throw new InvalidOperationException(description);
                checks++;
            }

            var legacyChest = JsonUtility.FromJson<ChestSpawnData>("{\"chestType\":0}");
            Check(legacyChest.ChestType == ChestType.Evil, "Legacy health chests must spawn as Evil.");

            var legacyPending = JsonUtility.FromJson<ContinuePlayingSave>("{\"hasUnfinishedStageData\":true,\"killedAllEnemies\":true}");
            Check(legacyPending.KilledAllEnemies && !HasPaid(legacyPending) && !IsResolved(legacyPending, 0),
                "An unpaid legacy chest wave must be available after combat was skipped.");

            var legacyPaid = JsonUtility.FromJson<ContinuePlayingSave>("{\"killedAllEnemies\":true,\"waveRewardsPaid\":true}");
            Check(HasPaid(legacyPaid), "A paid legacy chest wave must not reopen its chests.");
            legacyPending.MarkEndlessWavePaid(4);
            Check(HasPaid(legacyPending, 4) && !HasPaid(legacyPending, 5),
                "Nightmare uses its absolute wave payout watermark.");

            Invoke(legacyPending, "MigrateEvilChestCheckpoint", true, 5);
            Check(!legacyPending.KilledAllEnemies && !HasPaid(legacyPending, 5),
                "An unpaid legacy Nightmare chest wave restarts as a fight.");

            var paidNightmare = JsonUtility.FromJson<ContinuePlayingSave>(
                "{\"hasUnfinishedStageData\":true,\"killedAllEnemies\":true,\"lastEndlessWavePaid\":4}");
            Invoke(paidNightmare, "MigrateEvilChestCheckpoint", true, 4);
            Check(paidNightmare.KilledAllEnemies && HasPaid(paidNightmare, 4),
                "A paid Nightmare wave keeps the checkpoint at the end of the fight.");

            Invoke(legacyPaid, "MigrateEvilChestCheckpoint", true, 0);
            Check(legacyPaid.KilledAllEnemies && HasPaid(legacyPaid),
                "A paid campaign wave keeps its progress after replacing its chest.");

            var legacyOpened = JsonUtility.FromJson<ContinuePlayingSave>(
                "{\"hasUnfinishedStageData\":true,\"killedAllEnemies\":true,\"resolvedChestIndices\":[0],\"hp\":37,\"xp\":10}");
            Invoke(legacyOpened, "MigrateEvilChestCheckpoint", true, 0);
            Check(!legacyOpened.KilledAllEnemies && legacyOpened.HP == 37f && legacyOpened.XP == 10f && IsResolved(legacyOpened, 0),
                "A chest decision without a wave payout starts the fight and keeps the player's saved state.");
            legacyOpened.KilledAllEnemies = true;
            var migrated = Reload(legacyOpened);
            Invoke(migrated, "MigrateEvilChestCheckpoint", true, 0);
            Check(migrated.KilledAllEnemies, "Loading the migrated checkpoint does not re-arm a defeated fight.");

            var regularCombat = JsonUtility.FromJson<ContinuePlayingSave>(
                "{\"hasUnfinishedStageData\":true,\"killedAllEnemies\":true}");
            Invoke(regularCombat, "MigrateEvilChestCheckpoint", false, 0);
            Check(regularCombat.KilledAllEnemies, "Legacy combat waves keep their defeat state.");

            var newCombat = new ContinuePlayingSave { KilledAllEnemies = true };
            newCombat.Enable();
            Invoke(newCombat, "MigrateEvilChestCheckpoint", true, 0);
            Check(newCombat.KilledAllEnemies, "Fresh runs already use the replacement fight checkpoints.");

            var checkpoint = new ContinuePlayingSave { ActiveRoomId = 2, ActiveWaveId = 3, KilledAllEnemies = true };
            checkpoint.Enable();
            Invoke(checkpoint, "MarkChestResolved", 0);
            Invoke(checkpoint, "MarkChestResolved", 0);
            Invoke(checkpoint, "RecordEvilChestMaxHpPenalty", 0.2f);
            Invoke(checkpoint, "RecordEvilChestMaxHpPenalty", 0.2f);
            var restored = Reload(checkpoint);
            restored.ActiveRoomId = 2;
            restored.ActiveWaveId = 3;
            Check(restored.HasUnfinishedStageData && restored.KilledAllEnemies && IsResolved(restored, 0) && !IsResolved(restored, 1),
                "Continue reconstructs only the unanswered chest in a wave with multiple chests.");
            Check(Mathf.Approximately(PenaltyMultiplier(restored), 0.64f),
                "Old layouts retain the accumulated maximum HP cost after reload.");

            restored.ActiveWaveId++;
            Check(!restored.KilledAllEnemies && !IsResolved(restored, 0),
                "A new wave cannot inherit the preceding chest decisions.");
            restored = Reload(checkpoint);
            restored.ActiveRoomId++;
            Check(!restored.KilledAllEnemies && !IsResolved(restored, 0),
                "The next room clears chest state even before its wave index changes.");

            var sameIndices = new ContinuePlayingSave { KilledAllEnemies = true };
            Invoke(sameIndices, "MarkChestResolved", 0);
            sameIndices.MarkEndlessWavePaid(1);
            sameIndices.AdvanceEndlessCycle(1);
            Check(!sameIndices.KilledAllEnemies && !IsResolved(sameIndices, 0) && !HasPaid(sameIndices, 2),
                "A one-wave Nightmare layout resets chest decisions on the next cycle at the same indices.");

            restored.Disable();
            Check(!restored.HasUnfinishedStageData && Mathf.Approximately(PenaltyMultiplier(restored), 1f),
                "Starting a new run restores the base maximum HP.");

            return $"Chest checkpoints: {checks} checks passed.";
        }

        private static ContinuePlayingSave Reload(ContinuePlayingSave save) =>
            JsonUtility.FromJson<ContinuePlayingSave>(JsonUtility.ToJson(save));

        private static bool IsResolved(ContinuePlayingSave save, int index) =>
            (bool)Invoke(save, "IsChestResolved", index);

        private static bool HasPaid(ContinuePlayingSave save, int endlessWave = 0) =>
            (bool)Invoke(save, "IsWaveRewardPaid", endlessWave);

        private static float PenaltyMultiplier(ContinuePlayingSave save) =>
            (float)typeof(ContinuePlayingSave).GetProperty("EvilChestMaxHpMultiplier", InstanceMembers).GetValue(save);

        private static object Invoke(ContinuePlayingSave save, string method, params object[] args) =>
            typeof(ContinuePlayingSave).GetMethod(method, InstanceMembers).Invoke(save, args);
    }
}
