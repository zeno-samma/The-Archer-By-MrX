using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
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

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawElementalDamage();

            var levels = serializedObject.FindProperty("levels");
            int count = levels.arraySize;

            if (count > 0)
            {
                selectedLevel = EditorGUILayout.IntSlider($"Cấp (1–{count})", selectedLevel, 1, count);
                EditorGUILayout.HelpBox("Dòng cấp 1 đặt nền cho game Unity. Các dòng sau cộng thêm vào nền đến cấp tài khoản hiện tại. Các điểm Sức, Thân pháp, Ngoại công và Nội công được quy đổi rồi cộng vào chỉ số cơ bản. Chỉ số riêng của hero đang chọn được cộng sau đó.", MessageType.Info);
                var row = levels.GetArrayElementAtIndex(selectedLevel - 1);
                var end = row.GetEndProperty();
                if (row.NextVisible(true))
                {
                    do
                    {
                        if (SerializedProperty.EqualContents(row, end)) break;
                        EditorGUILayout.PropertyField(row, labels[row.name]);
                    } while (row.NextVisible(false));
                }
            }
            else
            {
                EditorGUILayout.HelpBox("Chọn bảng chỉ số PC để cấu hình các cấp.", MessageType.Info);
            }

            serializedObject.ApplyModifiedProperties();
            EditorGUILayout.Space();
            if (GUILayout.Button("Nạp bảng attrib_level.txt")) ImportTable();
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
