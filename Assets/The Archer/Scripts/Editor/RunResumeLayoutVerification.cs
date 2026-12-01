using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace MrX.EditorTools
{
    public static class RunResumeLayoutVerification
    {
        public static string Verify()
        {
            var database = ScriptableObject.CreateInstance<StageDatabase>();
            var other = CreateStage("other", 0);
            var previous = CreateStage("snapshot", 0);
            var current = CreateStage("registered", 1, previous);
            int checks = 0;

            try
            {
                SetStages(database, other, current);

                var run = new ContinuePlayingSave();
                run.Enable();
                run.RememberRun(current, StageDifficulty.Hard);
                SetUsableShuffle(run);
                Check(Resolves(database, run, 1, current), "Current layout resolves by stage ID", ref checks);

                run.RememberRun(current, StageDifficulty.Hard, previous.LayoutRevision);
                Check(Resolves(database, run, 1, previous), "Previous layout resolves by exact revision", ref checks);
                SetStages(database, current, other);
                Check(Resolves(database, run, 0, previous), "Reordering registered stages keeps the run attached", ref checks);

                run.RememberRun(current, StageDifficulty.Hard, 9);
                Check(!Resolves(database, run), "An unknown revision must fail even with the same shuffle shape", ref checks);
                run.RememberRun(current, StageDifficulty.Hard, 0);
                run.RememberStage("missing");
                Check(!Resolves(database, run, legacyStageIndex: 0), "Missing stage ID must not use the selected stage", ref checks);
                run.RememberStage(null);
                Check(Resolves(database, run, 0, previous, 0), "Legacy checkpoint can resolve its selected stage", ref checks);
                Check(!Resolves(database, run, legacyStageIndex: -1) && !Resolves(database, run, legacyStageIndex: 2),
                    "Invalid legacy indices cannot be clamped or wrapped", ref checks);
                run.RememberRun(current, StageDifficulty.Hard, 0);

                SetStages(database, current, current);
                Check(!Resolves(database, run), "Ambiguous registered stage IDs cannot load a run", ref checks);
                SetStages(database, current, other);

                run.ActiveRoomId = 3;
                Check(!Resolves(database, run), "Active room range is checked", ref checks);
                run.ActiveRoomId = 0;
                run.ActiveWaveId = 2;
                Check(!Resolves(database, run), "Active wave range uses its shuffled room", ref checks);
                run.ActiveWaveId = 1;
                run.ShuffledRoomIndices[2] = 2;
                Check(!Resolves(database, run), "Duplicate room indices cannot load", ref checks);
                SetUsableShuffle(run);
                run.ShuffledRoomIndices[0] = 1;
                run.ShuffledRoomIndices[1] = 2;
                Check(!Resolves(database, run), "Rooms stay within their shuffle groups", ref checks);
                SetUsableShuffle(run);
                run.ShuffledWaveIndices[0] = new[] { 0, 0 };
                Check(!Resolves(database, run), "Duplicate wave indices cannot load", ref checks);
                SetUsableShuffle(run);
                run.ShuffledWaveIndices[2] = new[] { 1, 0, 2 };
                Check(!Resolves(database, run), "Waves stay within their shuffle groups", ref checks);
                SetUsableShuffle(run);
                run.ShuffledWaveIndices[0] = new ContinuePlayingSave.ArrayWrapper();
                Check(!Resolves(database, run), "Missing nested wave data is rejected safely", ref checks);
                SetUsableShuffle(run);
                run.ShuffledWaveIndices[0] = new[] { 0 };
                Check(!Resolves(database, run), "A truncated wave order cannot load", ref checks);
                SetUsableShuffle(run);
                var restored = JsonUtility.FromJson<ContinuePlayingSave>(JsonUtility.ToJson(run));
                Check(Resolves(database, restored, 0, previous), "Serialized checkpoint retains the previous layout and shuffle", ref checks);

                return $"Run resume layout checks passed: {checks}";
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(database);
                UnityEngine.Object.DestroyImmediate(current);
                UnityEngine.Object.DestroyImmediate(previous);
                UnityEngine.Object.DestroyImmediate(other);
            }
        }

        private static void SetUsableShuffle(ContinuePlayingSave run)
        {
            run.SaveShuffleData(new[] { 2, 1, 0 }, new ContinuePlayingSave.ArrayWrapper[]
            {
                new[] { 1, 0 },
                new[] { 0 },
                new[] { 0, 2, 1 }
            });
            run.ActiveRoomId = 0;
            run.ActiveWaveId = 1;
        }

        private static bool Resolves(StageDatabase database, ContinuePlayingSave run, int index = -1,
            StageData layout = null, int legacyStageIndex = -1)
        {
            var resolve = typeof(StageDatabase).GetMethod("TryGetResumeLayout", BindingFlags.Instance | BindingFlags.NonPublic);
            object[] args = { run, -1, null, legacyStageIndex };
            bool resolved = (bool)resolve.Invoke(database, args);
            return resolved && (index == -1 || ((int)args[1] == index && ReferenceEquals(args[2], layout)));
        }

        private static void Check(bool condition, string scenario, ref int checks)
        {
            if (!condition) throw new InvalidOperationException(scenario);
            checks++;
        }

        private static StageData CreateStage(string id, int revision, StageData previous = null)
        {
            var stage = ScriptableObject.CreateInstance<StageData>();
            using var serialized = new SerializedObject(stage);
            serialized.FindProperty("stageId").stringValue = id;
            serialized.FindProperty("layoutRevision").intValue = revision;
            serialized.FindProperty("previousRunLayout").objectReferenceValue = previous;
            var rooms = serialized.FindProperty("rooms");
            rooms.arraySize = 3;
            ConfigureRoom(rooms.GetArrayElementAtIndex(0), 7, 0, 5, 5);
            ConfigureRoom(rooms.GetArrayElementAtIndex(1), 0, 0);
            ConfigureRoom(rooms.GetArrayElementAtIndex(2), 7, 8, 8);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return stage;
        }

        private static void ConfigureRoom(SerializedProperty room, int group, params int[] waveGroups)
        {
            room.FindPropertyRelative("groupId").intValue = group;
            var waves = room.FindPropertyRelative("waves");
            waves.arraySize = waveGroups.Length;
            for (int index = 0; index < waveGroups.Length; index++)
                waves.GetArrayElementAtIndex(index).FindPropertyRelative("groupId").intValue = waveGroups[index];
        }

        private static void SetStages(StageDatabase database, params StageData[] stages)
        {
            using var serialized = new SerializedObject(database);
            var property = serialized.FindProperty("stages");
            property.arraySize = stages.Length;
            for (int index = 0; index < stages.Length; index++)
                property.GetArrayElementAtIndex(index).objectReferenceValue = stages[index];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
