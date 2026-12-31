using MrX.EditorTools;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using MrX.Armory;
using MrX.Progression;
using MrX.Skills;
using UnityEditor;
using UnityEngine;

namespace MrX.Combat
{
    [CustomEditor(typeof(PcCharacterBaseStats))]
    internal sealed class PcCharacterBaseStatsInspector : Editor
    {
        private static readonly Dictionary<string, GUIContent> labels = typeof(PcCharacterBaseStats.LevelStats)
            .GetFields().ToDictionary(field => field.Name, field => new GUIContent(
                BilingualFields.Text(field),
                field.GetCustomAttribute<TooltipAttribute>()?.tooltip));

        private int selectedLevel = 1;
        private HeroClass previewClass = HeroClass.Ranger;

        public override void OnInspectorGUI()
        {
            using var labelColumn = BilingualFields.WideLabels();
            var stats = (PcCharacterBaseStats)target;
            serializedObject.Update();
            DrawElementalDamage();
            DrawAutoPotential();
            DrawLevelUpRewards();
            DrawTreeSkillPoints(stats);

            var levels = serializedObject.FindProperty("levels");
            int count = levels.arraySize;

            if (count > 0)
            {
                selectedLevel = EditorGUILayout.IntSlider($"Preview Level · Cấp xem trước (1–{count})", selectedLevel, 1, count);
                previewClass = (HeroClass)EditorGUILayout.EnumPopup("Preview Class · Lớp hero xem trước", previewClass);
                serializedObject.ApplyModifiedProperties();
                DrawAccountPreview(stats);

                EditorGUILayout.HelpBox("Cấp tài khoản 1 đặt chỉ số nền và điểm ban đầu. Từ cấp 2, có thể bật Riêng cấp này cho từng loại điểm thưởng.", MessageType.Info);
                var row = levels.GetArrayElementAtIndex(selectedLevel - 1);
                var end = row.GetEndProperty();
                if (row.NextVisible(true))
                {
                    do
                    {
                        if (SerializedProperty.EqualContents(row, end)) break;
                        if (selectedLevel > 1 && row.name == nameof(PcCharacterBaseStats.LevelStats.PotentialPoints))
                            DrawLevelReward(row, stats.PotentialPointsPerLevel);
                        else if (selectedLevel > 1 && row.name == nameof(PcCharacterBaseStats.LevelStats.SkillPoints))
                            DrawLevelReward(row, stats.GetSkillPointReward(selectedLevel));
                        else
                            EditorGUILayout.PropertyField(row, labels[row.name]);
                    } while (row.NextVisible(false));
                }
            }
            else
            {
                EditorGUILayout.HelpBox("Chọn bảng chỉ số PC để cấu hình các cấp.", MessageType.Info);
            }

            if (serializedObject.ApplyModifiedProperties()) Repaint();
            EditorGUILayout.Space();
            if (GUILayout.Button("Nạp bảng attrib_level.txt")) ImportTable();
        }

        private void DrawAutoPotential()
        {
            EditorGUILayout.LabelField("Auto Potential · Điểm tự cộng theo cấp tài khoản", EditorStyles.boldLabel);
            BilingualFields.Field(serializedObject.FindProperty("rangerPotential"));
            BilingualFields.Field(serializedObject.FindProperty("magePotential"));
            BilingualFields.Field(serializedObject.FindProperty("thiefPotential"));
            BilingualFields.Field(serializedObject.FindProperty("knightPotential"));
            BilingualFields.Field(serializedObject.FindProperty("guardianPotential"));
            BilingualFields.Field(serializedObject.FindProperty("unassignedPotential"));
            EditorGUILayout.Space();
        }

        private void DrawAccountPreview(PcCharacterBaseStats stats)
        {
            var total = stats.GetGameplayBase(selectedLevel, previewClass);
            EditorGUILayout.LabelField("Account Base · Chỉ số nền tích lũy", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"Sức {total.Strength} · Thân {total.Dexterity} · Ngoại {total.Vitality} · Nội {total.Energy}");
            EditorGUILayout.LabelField($"Sinh lực {total.HitPoints} · Nội lực {total.Mana} · Vật công {total.PhysicalDamage} · Pháp công {total.MagicDamage}");
            EditorGUILayout.LabelField($"Đánh trúng {total.Accuracy} · Né tránh {total.Defence}");
            EditorGUILayout.LabelField($"Đã nhận {total.PotentialPoints} điểm tiềm năng · {total.SkillPoints} điểm kỹ năng");
        }

        private void DrawLevelUpRewards()
        {
            EditorGUILayout.LabelField("Account Level-Up Rewards · Thưởng khi tăng cấp tài khoản", EditorStyles.boldLabel);
            BilingualFields.Field(serializedObject.FindProperty("potentialPointsPerLevel"));
            BilingualFields.Field(serializedObject.FindProperty("skillPointsPerLevel"));
            EditorGUILayout.Space();
        }

        private void DrawTreeSkillPoints(PcCharacterBaseStats stats)
        {
            EditorGUILayout.LabelField("Skill Tree Points · Điểm kỹ năng sau khi đạt cấp mở cây", EditorStyles.boldLabel);
            BilingualFields.Field(serializedObject.FindProperty("treeSkillPointsFromLevel"));
            BilingualFields.Field(serializedObject.FindProperty("treeSkillPointsPerLevel"));
            serializedObject.ApplyModifiedProperties();

            var tree = Resources.Load<SkillTreeDatabase>(SkillTreeDatabase.ResourcePath);
            if (tree != null && stats.LevelCount > 0)
            {
                int opens = tree.RequiredAccountLevel, from = stats.TreeSkillPointsFromLevel;
                int last = Mathf.Min(stats.LevelCount, PlayerXpCurve.Evaluate(PlayerXpCurve.MaxTotalXp).Level);
                int cost = tree.GetNodes(null).Sum(node => node.MaxRank * node.PointsPerRank);
                var totals = new[] { opens, opens + 10, last }.Where(level => level <= last).Distinct()
                    .Select(level => $"Cấp {level}: {stats.GetGameplayBase(level, HeroClass.Unassigned).SkillPoints} điểm");
                EditorGUILayout.HelpBox($"Tổng điểm khi đạt · {string.Join(" · ", totals)}\n" +
                    $"Cả cây cần {cost} điểm. Cấp tài khoản cao nhất trong game là {last}.", MessageType.Info);
                if (from != opens)
                    EditorGUILayout.HelpBox($"Cây kỹ năng mở từ cấp {opens}. " + (from < opens
                        ? $"Điểm của cấp {from}–{opens - 1} sẽ dồn vào lúc mở cây."
                        : $"Từ cấp {opens} đến {from - 1}, người chơi mở cây nhưng chưa có điểm."), MessageType.Warning);
            }
            EditorGUILayout.Space();
        }

        private static void DrawLevelReward(SerializedProperty points, int defaultPoints)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                bool hasOverride = points.intValue != PcCharacterBaseStats.UseDefaultLevelUpReward;
                bool useOverride = EditorGUILayout.ToggleLeft("Override · Riêng cấp này", hasOverride, GUILayout.Width(165));
                if (useOverride != hasOverride)
                    points.intValue = useOverride ? defaultPoints : PcCharacterBaseStats.UseDefaultLevelUpReward;

                if (useOverride) EditorGUILayout.PropertyField(points, labels[points.name]);
                else EditorGUILayout.LabelField(labels[points.name], new GUIContent(defaultPoints.ToString()));
            }
        }

        private void DrawElementalDamage()
        {
            var countering = serializedObject.FindProperty("counteringDamagePercent");
            var countered = serializedObject.FindProperty("counteredDamagePercent");

            EditorGUILayout.LabelField("Elemental Damage · Sát thương Ngũ Hành trong game", EditorStyles.boldLabel);
            BilingualFields.Field(countering);
            BilingualFields.Field(countered);

            const string signedPercent = "+0.##;-0.##;0";
            var culture = CultureInfo.GetCultureInfo("vi-VN");
            string bonus = countering.floatValue.ToString(signedPercent, culture);
            string penalty = countered.floatValue.ToString(signedPercent, culture);
            EditorGUILayout.HelpBox($"Khắc hệ · Gây {bonus}% · Nhận {penalty}%\nBị khắc hệ · Gây {penalty}% · Nhận {bonus}%", MessageType.Info);
            EditorGUILayout.Space();
        }

        private void ImportTable()
        {
            string path = EditorUtility.OpenFilePanel("Chọn bảng chỉ số nhân vật PC", "", "txt");
            if (string.IsNullOrEmpty(path)) return;

            var stats = (PcCharacterBaseStats)target;
            try
            {
                string contents = File.ReadAllText(path);
                Undo.RecordObject(stats, "Import PC character base stats");
                stats.ImportTable(contents);
                EditorUtility.SetDirty(stats);
                AssetDatabase.SaveAssetIfDirty(stats);
                selectedLevel = 1;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException ||
                error is FormatException || error is OverflowException)
            {
                EditorUtility.DisplayDialog("Lỗi đọc bảng chỉ số", error.Message, "Đóng");
            }
        }
    }
}
