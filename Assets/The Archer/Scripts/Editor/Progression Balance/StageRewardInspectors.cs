using System;
using System.Linq;
using MrX.Armory;
using MrX.Enemy;
using UnityEditor;
using UnityEngine;

namespace MrX.EditorTools
{
    [CustomEditor(typeof(StageDatabase), true), CanEditMultipleObjects]
    internal sealed class StageDatabaseRewardInspector : Editor
    {
        private readonly StageRewardSummary summary = new StageRewardSummary();

        public override void OnInspectorGUI()
        {
            if (!serializedObject.isEditingMultipleObjects)
            {
                serializedObject.Update();
                var stages = serializedObject.FindProperty("stages");
                var registered = Enumerable.Range(0, stages.arraySize)
                    .Select(index => stages.GetArrayElementAtIndex(index).objectReferenceValue as StageData)
                    .Where(stage => stage).ToArray();

                summary.DrawHeader(registered.Any(stage => stage.UsesDifficulties));
                foreach (var stage in registered)
                {
                    using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                    {
                        using (new EditorGUILayout.HorizontalScope())
                        {
                            EditorGUILayout.LabelField(string.IsNullOrEmpty(stage.StageName) ? stage.name : stage.StageName,
                                EditorStyles.boldLabel);
                            if (GUILayout.Button("Open · Mở ải", GUILayout.ExpandWidth(false)))
                                Selection.activeObject = stage;
                        }
                        summary.DrawStage(stage);
                    }
                }

                if (registered.Length == 0)
                    EditorGUILayout.HelpBox("Database chưa đăng ký ải nào.", MessageType.Info);
                EditorGUILayout.Space();
            }

            BilingualFields.DrawAll(serializedObject);
        }
    }

    [CustomEditor(typeof(StageData), true), CanEditMultipleObjects]
    internal sealed class StageDataRewardInspector : Editor
    {
        private readonly StageRewardSummary summary = new StageRewardSummary();

        public override void OnInspectorGUI()
        {
            if (!serializedObject.isEditingMultipleObjects && target is StageData stage)
            {
                summary.DrawHeader(stage.UsesDifficulties);
                summary.DrawStage(stage, showHistory: true);
                EditorGUILayout.Space();
            }

            BilingualFields.DrawAll(serializedObject);
        }
    }

    internal sealed class StageRewardSummary
    {
        private const string EnemiesPath = "Assets/The Archer/Scriptables/Enemies Database.asset";
        private const string ArmoryPath = "Assets/The Archer/Scriptables/Armory/Armory Database.asset";
        private StageDifficulty difficulty;
        private AbstractEnemiesDatabase enemies;
        private ArmoryDatabase armory;
        private ILookup<(string, StageDifficulty), BalanceTelemetryReader.Run> clears;
        private string readError;

        internal void DrawHeader(bool showDifficulty)
        {
            using var labelColumn = BilingualFields.WideLabels();
            EditorGUILayout.LabelField("Clear Rewards · Thưởng khi thắng ải", EditorStyles.boldLabel);
            if (showDifficulty)
                difficulty = (StageDifficulty)EditorGUILayout.EnumPopup("Preview Difficulty · Độ khó xem trước", difficulty);

            if (GUILayout.Button("Reload Telemetry · Đọc lại nhật ký chơi") || clears == null)
            {
                BalanceTelemetryReader.TryReadRuns(BalanceTelemetryReader.DefaultDirectory, out var runs, out readError);
                clears = runs.Where(run => run.Won && !run.Trial).ToLookup(run => (run.StageId, run.Difficulty));
                enemies = AssetDatabase.LoadAssetAtPath<AbstractEnemiesDatabase>(EnemiesPath);
                armory = AssetDatabase.LoadAssetAtPath<ArmoryDatabase>(ArmoryPath);
            }

            EditorGUILayout.HelpBox("Thưởng gốc lấy từ các wave theo thứ tự trong asset. Gold thực nhận có thể thay đổi theo vật phẩm rơi, rương và buff rune. Lịch sử dùng XP tài khoản và chỉ tính lượt thắng chơi từ đầu ngoài Trial.", MessageType.Info);
            if (readError != null)
                EditorGUILayout.HelpBox($"Không đọc được telemetry. {readError}", MessageType.Warning);
        }

        internal void DrawStage(StageData stage, bool showHistory = false)
        {
            using var labelColumn = BilingualFields.WideLabels();
            StageDifficulty stageDifficulty = stage.UsesDifficulties ? difficulty : StageDifficulty.Basic;
            bool endless = stage.IsEndless(stageDifficulty);
            var rewards = ProgressionBalanceModel.ConfiguredClear(stage, stageDifficulty, enemies);

            EditorGUILayout.LabelField(endless ? "Cycle Reward · Thưởng gốc của một vòng" : $"Base Reward · Thưởng gốc ({stageDifficulty})", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Gold · Vàng", rewards.Gold.ToString("N0"));
            EditorGUILayout.LabelField("Gem · Ngọc", rewards.Gems.ToString("N0"));
            EditorGUILayout.LabelField("Run XP · Kinh nghiệm trong trận", rewards.Xp.ToString("#,0.##"));
            foreach (var reward in rewards.OtherCurrencies.OrderBy(reward => reward.Key, StringComparer.Ordinal))
                EditorGUILayout.LabelField(reward.Key, reward.Value.ToString("N0"));

            foreach (var shard in rewards.Shards.OrderBy(shard => shard.Key, StringComparer.Ordinal))
            {
                var hero = armory?.Heroes?.FirstOrDefault(candidate => candidate && candidate.Id == shard.Key);
                EditorGUILayout.LabelField($"Hero Card · Thẻ {hero?.Name ?? shard.Key}", shard.Value.ToString("N0"));
            }

            if (endless)
            {
                EditorGUILayout.LabelField("Nightmare vô hạn · không có mốc clear ải.", EditorStyles.wordWrappedMiniLabel);
                return;
            }

            DrawObserved(stage, stageDifficulty, showHistory);
        }

        private void DrawObserved(StageData stage, StageDifficulty stageDifficulty, bool showHistory)
        {
            var samples = clears[(stage.StageId, stageDifficulty)].ToArray();
            if (samples.Length == 0)
            {
                if (readError == null)
                    EditorGUILayout.LabelField("Chưa có lượt thắng đầy đủ được ghi log.", EditorStyles.wordWrappedMiniLabel);
                return;
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"Trung bình mỗi lượt thắng · {samples.Length:N0} mẫu", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Play Time · Thời gian chơi", Duration(samples.Average(run => run.Seconds)));
            EditorGUILayout.LabelField("Gold / Gem", $"{samples.Average(run => run.Gold):N1} / {samples.Average(run => run.Gems):N1}");
            EditorGUILayout.LabelField("Account XP · Kinh nghiệm tài khoản", $"{samples.Average(run => run.Xp):N1}");
            if (!showHistory) return;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Recent Wins · Các lượt thắng gần nhất", EditorStyles.boldLabel);
            DrawHistoryRow("Lần", "Thời gian", "Gold", "Gem", "Account XP · Kinh nghiệm tài khoản", EditorStyles.miniBoldLabel);
            for (int index = samples.Length - 1; index >= Math.Max(0, samples.Length - 5); index--)
            {
                var run = samples[index];
                DrawHistoryRow($"{index + 1:N0}", Duration(run.Seconds), $"{run.Gold:N0}", $"{run.Gems:N0}", $"{run.Xp:N0}", EditorStyles.miniLabel);
            }
        }

        private static void DrawHistoryRow(string number, string time, string gold, string gems, string xp, GUIStyle style)
        {
            Rect row = EditorGUILayout.GetControlRect(false);
            float width = row.width / 5;
            Rect cell = new Rect(row.x, row.y, width, row.height);
            EditorGUI.LabelField(cell, number, style);
            cell.x += width;
            EditorGUI.LabelField(cell, time, style);
            cell.x += width;
            EditorGUI.LabelField(cell, gold, style);
            cell.x += width;
            EditorGUI.LabelField(cell, gems, style);
            cell.x += width;
            EditorGUI.LabelField(cell, xp, style);
        }

        private static string Duration(double totalSeconds)
        {
            totalSeconds = Math.Round(totalSeconds);
            return $"{Math.Floor(totalSeconds / 60):0}:{totalSeconds % 60:00}";
        }
    }
}
