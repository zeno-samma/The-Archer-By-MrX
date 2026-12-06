using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using MrX.Armory;
using UnityEditor;
using UnityEngine;

namespace MrX.Combat
{
    [CustomEditor(typeof(PcCharacterBaseStats))]
    internal sealed class PcCharacterBaseStatsInspector : Editor
    {
        private static readonly Dictionary<string, GUIContent> labels = typeof(PcCharacterBaseStats.LevelStats)
            .GetFields().ToDictionary(field => field.Name, field => new GUIContent(
                field.GetCustomAttribute<InspectorNameAttribute>()?.displayName ?? field.Name,
                field.GetCustomAttribute<TooltipAttribute>()?.tooltip));

        private int selectedLevel = 1;
        private HeroClass previewClass = HeroClass.Ranger;

        public override void OnInspectorGUI()
        {
            var stats = (PcCharacterBaseStats)target;
            serializedObject.Update();
            DrawElementalDamage();
            DrawAutoPotential();
            DrawLevelUpRewards();

            var levels = serializedObject.FindProperty("levels");
            int count = levels.arraySize;

            if (count > 0)
            {
                selectedLevel = EditorGUILayout.IntSlider($"Cấp độ player xem trước (1–{count})", selectedLevel, 1, count);
                previewClass = (HeroClass)EditorGUILayout.EnumPopup("Lớp hero xem trước", previewClass);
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
                            DrawLevelReward(row, stats.SkillPointsPerLevel);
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
            EditorGUILayout.LabelField("Tự cộng theo cấp độ player (Auto Potential)", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("rangerPotential"),
                new GUIContent("Cung thủ (Ranger)", "Sức tăng vật công, Thân tăng đánh trúng và né tránh, Ngoại tăng sinh lực."), true);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("magePotential"),
                new GUIContent("Pháp sư (Mage)", "Tham chiếu Minh Giáo · Kiếm Minh (11/2)."), true);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("thiefPotential"),
                new GUIContent("Đạo tặc (Thief)", "Tham chiếu Đoàn Thị · Chỉ Đoàn (12/1)."), true);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("unassignedPotential"),
                new GUIContent("Chưa gán lớp (Unassigned)", "Tham chiếu Tân Thủ (0/0)."), true);
            EditorGUILayout.Space();
        }

        private void DrawAccountPreview(PcCharacterBaseStats stats)
        {
            var total = stats.GetGameplayBase(selectedLevel, previewClass);
            EditorGUILayout.LabelField("Chỉ số nền tích lũy (Account Base)", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"Sức {total.Strength} · Thân {total.Dexterity} · Ngoại {total.Vitality} · Nội {total.Energy}");
            EditorGUILayout.LabelField($"Sinh lực {total.HitPoints} · Nội lực {total.Mana} · Vật công {total.PhysicalDamage} · Pháp công {total.MagicDamage}");
            EditorGUILayout.LabelField($"Đánh trúng {total.Accuracy} · Né tránh {total.Defence}");
            EditorGUILayout.LabelField($"Đã nhận {total.PotentialPoints} điểm tiềm năng · {total.SkillPoints} điểm kỹ năng");
        }

        private void DrawLevelUpRewards()
        {
            EditorGUILayout.LabelField("Thưởng khi tăng cấp tài khoản (Account Level-Up Rewards)", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("potentialPointsPerLevel"),
                new GUIContent("Điểm tiềm năng mỗi cấp (Potential Points)",
                    "Dùng từ cấp tài khoản 2. Điểm nhận được phân bổ theo tỷ trọng của lớp hero."));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("skillPointsPerLevel"),
                new GUIContent("Điểm kỹ năng mỗi cấp (Skill Points)",
                    "Dùng từ cấp tài khoản 2 và được tính vào tổng điểm kỹ năng tích lũy."));
            EditorGUILayout.Space();
        }

        private static void DrawLevelReward(SerializedProperty points, int defaultPoints)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                bool hasOverride = points.intValue != PcCharacterBaseStats.UseDefaultLevelUpReward;
                bool useOverride = EditorGUILayout.ToggleLeft("Riêng cấp này", hasOverride, GUILayout.Width(105));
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

            EditorGUILayout.LabelField("Sát thương Ngũ Hành trong Unity", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(countering, new GUIContent("Gây sát thương khi khắc hệ (%)"));
            EditorGUILayout.PropertyField(countered, new GUIContent("Gây sát thương khi bị khắc hệ (%)"));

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
