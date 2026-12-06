using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MrX.Combat
{
    [CustomEditor(typeof(PcEnemyStatsData))]
    internal sealed class PcEnemyStatsDataInspector : Editor
    {
        private const int MinLevel = 1;
        private const int MaxLevel = 100;

        private static readonly string[] ProfileNames = { "Quái thường", "Boss" };
        private static readonly string[] ProfileKeys = { PcEnemyStatsData.EnemyProfileKey, PcEnemyStatsData.BossProfileKey };
        private static readonly string[] ElementNames = { "Trung tính", "Kim", "Mộc", "Thủy", "Hỏa", "Thổ" };
        private static readonly WuxingElement[] Elements =
        {
            WuxingElement.None, WuxingElement.Metal, WuxingElement.Wood,
            WuxingElement.Water, WuxingElement.Fire, WuxingElement.Earth
        };
        private static readonly string[] ChannelNames = { "Vật lý", "Độc", "Băng", "Hỏa", "Lôi" };
        private static readonly DamageType[] Channels =
        {
            DamageType.Physical, DamageType.Poison, DamageType.Freezing, DamageType.Burning, DamageType.Shock
        };
        private static readonly string[] CurveModes = { "Tuyến tính", "Bậc hai", "Căn bậc hai" };

        private int selectedProfile;
        private int selectedLevel = 10;
        private int selectedElement;
        private bool showRanks;
        private bool showRankCurves;
        private bool showAccountScaling;

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            showAccountScaling = EditorGUILayout.Foldout(showAccountScaling, "Dữ liệu NPC theo cấp tài khoản", true);
            if (showAccountScaling)
            {
                using var indent = new EditorGUI.IndentLevelScope();
                EditorGUILayout.PropertyField(serializedObject.FindProperty("npcGrowthTable"), new GUIContent("Bảng tăng trưởng NPC"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("scaledEnemyHealthAtLevelOne"), new GUIContent("HP nền quái cấp 1"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("scaledEnemyAttackAtLevelOne"), new GUIContent("ATK nền quái cấp 1"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("scaledBossHealthAtLevelOne"), new GUIContent("HP nền boss cấp 1"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("scaledBossAttackAtLevelOne"), new GUIContent("ATK nền boss cấp 1"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("nightmareBossNpcId"),
                    new GUIContent("Mã NPC boss Ác Mộng (Nightmare Boss NPC ID)",
                        "Dùng chung hồ sơ này cho boss ở độ khó Ác Mộng. Đặt 0 để dùng hồ sơ riêng của từng boss."));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("npcBindings"), new GUIContent("Ghép quái ArcBorn với NPC nguồn"), true);
            }

            selectedProfile = GUILayout.Toolbar(selectedProfile, ProfileNames);
            DrawReferenceStats();
            selectedLevel = EditorGUILayout.IntSlider("Cấp xem trước", selectedLevel, MinLevel, MaxLevel);
            selectedElement = EditorGUILayout.Popup("Hệ xem trước", selectedElement, ElementNames);

            string profileKey = ProfileKeys[selectedProfile];
            var tables = serializedObject.FindProperty("tables");
            var profile = FindByKey(tables.FindPropertyRelative("profiles"), profileKey);
            if (profile == null)
            {
                EditorGUILayout.HelpBox($"Thiếu hồ sơ {profileKey} trong bảng chỉ số.", MessageType.Warning);
                serializedObject.ApplyModifiedProperties();
                return;
            }

            DrawPreview(profileKey);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Các mốc chỉ số theo cấp", EditorStyles.boldLabel);
            DrawCurve(profile.FindPropertyRelative("life"), "Sinh lực");
            DrawCurve(profile.FindPropertyRelative("lifeReplenish"), "Hồi sinh lực");
            DrawCurve(profile.FindPropertyRelative("accuracy"), "Điểm đánh trúng");
            DrawCurve(profile.FindPropertyRelative("defense"), "Điểm né tránh");
            DrawCurve(profile.FindPropertyRelative("minDamage"), "Giới hạn sát thương thấp");
            DrawCurve(profile.FindPropertyRelative("maxDamage"), "Giới hạn sát thương cao");

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Chỉ số theo kênh sát thương", EditorStyles.boldLabel);
            var resistances = profile.FindPropertyRelative("resistance");
            var damage = profile.FindPropertyRelative("damageBase");
            var magic = profile.FindPropertyRelative("magicBase");
            var rankSets = tables.FindPropertyRelative("rankCurveSets");
            DrawChannels(resistances, rankSets, "Kháng");
            DrawChannels(damage, rankSets, "Sát thương cơ sở");
            DrawChannels(magic, rankSets, "Sát thương phép cơ sở");

            showRanks = EditorGUILayout.Foldout(showRanks, $"Bảng bậc hệ {ElementNames[selectedElement]}", true);
            if (showRanks)
            {
                using var indent = new EditorGUI.IndentLevelScope();
                EditorGUILayout.HelpBox("Bậc 0 cho giá trị 0 khi kênh dùng bảng bậc. Các bậc của mỗi hệ áp dụng chung cho quái thường và boss.", MessageType.Info);
                DrawRanks(tables.FindPropertyRelative("resistanceRanks"), "Bậc kháng", 3);
                DrawRanks(tables.FindPropertyRelative("attackRanks"), "Bậc sát thương", 2);
            }

            showRankCurves = EditorGUILayout.Foldout(showRankCurves, "Các bảng mốc theo bậc", true);
            if (showRankCurves)
            {
                using var indent = new EditorGUI.IndentLevelScope();
                var displayedKeys = new HashSet<string>();
                DrawRankCurves(resistances, rankSets, displayedKeys, "Kháng");
                DrawRankCurves(damage, rankSets, displayedKeys, "Sát thương");
                DrawRankCurves(magic, rankSets, displayedKeys, "Sát thương phép");
            }

            if (serializedObject.ApplyModifiedProperties()) Repaint();
        }

        private void DrawReferenceStats()
        {
            bool isBoss = selectedProfile == 1;
            var health = serializedObject.FindProperty(isBoss ? "bossHealthAtReferenceLevel" : "enemyHealthAtReferenceLevel");
            var damage = serializedObject.FindProperty(isBoss ? "bossDamageAtReferenceLevel" : "enemyDamageAtReferenceLevel");

            using var section = new EditorGUILayout.VerticalScope(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Chỉ số nền Unity ở cấp 10", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(health, new GUIContent("Sinh lực nền"));
            EditorGUILayout.PropertyField(damage, new GUIContent("Sát thương nền"));
            EditorGUILayout.LabelField("Chỉ số riêng của từng quái và boss được cộng từ Enemies Database.",
                EditorStyles.wordWrappedMiniLabel);
        }

        private void DrawPreview(string profileKey)
        {
            try
            {
                var data = (PcEnemyStatsData)target;
                if (!data.TryEvaluateProfile(profileKey, selectedLevel, Elements[selectedElement], out var stats))
                {
                    EditorGUILayout.HelpBox("Không tính được chỉ số từ hồ sơ đã chọn.", MessageType.Warning);
                    return;
                }

                using var section = new EditorGUILayout.VerticalScope(EditorStyles.helpBox);
                EditorGUILayout.LabelField("Chỉ số theo bảng PC", EditorStyles.boldLabel);
                EditorGUILayout.LabelField("Sinh lực", stats.Life.ToString("N0"));
                EditorGUILayout.LabelField("Hồi sinh lực", stats.LifeReplenish.ToString("N0"));
                EditorGUILayout.LabelField("Điểm đánh trúng", stats.Accuracy.ToString("N0"));
                EditorGUILayout.LabelField("Điểm né tránh", stats.Defense.ToString("N0"));
                EditorGUILayout.LabelField("Biên sát thương", $"{stats.MinDamage:N0}–{stats.MaxDamage:N0}");
                EditorGUILayout.LabelField("Bảng hiển thị chỉ số nguồn PC. Unity quy đổi sinh lực và sát thương theo nền cấp 10 của nhóm rồi áp hệ số ải.",
                    EditorStyles.wordWrappedMiniLabel);

                DrawPreviewRow("Kênh sát thương", "Kháng", "Sát thương", "Sát thương phép");
                for (int i = 0; i < Channels.Length; i++)
                {
                    var channel = Channels[i];
                    DrawPreviewRow(ChannelNames[i], stats.Resistance(channel).ToString("N0"),
                        stats.DamageBase(channel).ToString("N0"), stats.MagicBase(channel).ToString("N0"));
                }
            }
            catch (Exception error) when (error is InvalidOperationException or ArgumentException or ArithmeticException
                or NullReferenceException or IndexOutOfRangeException)
            {
                EditorGUILayout.HelpBox("Không xem trước được. Kiểm tra bảng bậc và thứ tự các mốc chỉ số.", MessageType.Warning);
            }
        }

        private static void DrawPreviewRow(string name, string resistance, string damage, string magic)
        {
            using var row = new EditorGUILayout.HorizontalScope();
            EditorGUILayout.LabelField(name, GUILayout.MinWidth(75));
            EditorGUILayout.LabelField(resistance, GUILayout.MinWidth(43));
            EditorGUILayout.LabelField(damage, GUILayout.MinWidth(65));
            EditorGUILayout.LabelField(magic, GUILayout.MinWidth(90));
        }

        private static SerializedProperty FindByKey(SerializedProperty entries, string key)
        {
            for (int i = 0; i < entries.arraySize; i++)
            {
                var entry = entries.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("key").stringValue == key) return entry;
            }
            return null;
        }

        private static void DrawChannels(SerializedProperty channels, SerializedProperty rankSets, string title)
        {
            channels.isExpanded = EditorGUILayout.Foldout(channels.isExpanded, title, true);
            if (!channels.isExpanded) return;
            if (channels.arraySize != ChannelNames.Length)
            {
                EditorGUILayout.HelpBox("Bảng phải có đủ 5 kênh sát thương.", MessageType.Warning);
                return;
            }

            using var indent = new EditorGUI.IndentLevelScope();
            for (int i = 0; i < channels.arraySize; i++)
            {
                var channel = channels.GetArrayElementAtIndex(i);
                string rankSet = channel.FindPropertyRelative("rankCurveSet").stringValue;
                if (string.IsNullOrEmpty(rankSet))
                {
                    DrawCurve(channel.FindPropertyRelative("direct"), ChannelNames[i]);
                    continue;
                }

                channel.isExpanded = EditorGUILayout.Foldout(channel.isExpanded, ChannelNames[i], true);
                if (!channel.isExpanded) continue;

                using var channelIndent = new EditorGUI.IndentLevelScope();
                EditorGUILayout.LabelField("Bảng mốc theo bậc", rankSet);
                DrawDouble(channel.FindPropertyRelative("rankMultiplier"), new GUIContent("Hệ số kênh"));
                if (FindByKey(rankSets, rankSet) == null)
                    EditorGUILayout.HelpBox("Không tìm thấy bảng mốc theo bậc của kênh này.", MessageType.Warning);
            }
        }

        private void DrawRanks(SerializedProperty ranks, string title, int maxRank)
        {
            if (ranks.arraySize != Elements.Length || ranks.GetArrayElementAtIndex(selectedElement)
                    .FindPropertyRelative("values").arraySize != ChannelNames.Length)
            {
                EditorGUILayout.HelpBox("Bảng bậc phải có 6 hệ và 5 kênh cho mỗi hệ.", MessageType.Warning);
                return;
            }

            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            var values = ranks.GetArrayElementAtIndex(selectedElement).FindPropertyRelative("values");
            for (int i = 0; i < values.arraySize; i++)
            {
                var rank = values.GetArrayElementAtIndex(i);
                EditorGUI.BeginChangeCheck();
                int value = EditorGUILayout.DelayedIntField(ChannelNames[i], rank.intValue);
                if (EditorGUI.EndChangeCheck()) rank.intValue = Mathf.Clamp(value, 0, maxRank);
            }
        }

        private static void DrawRankCurves(SerializedProperty channels, SerializedProperty rankSets,
            HashSet<string> displayedKeys, string title)
        {
            for (int i = 0; i < channels.arraySize; i++)
            {
                string key = channels.GetArrayElementAtIndex(i).FindPropertyRelative("rankCurveSet").stringValue;
                if (string.IsNullOrEmpty(key) || !displayedKeys.Add(key)) continue;
                var rankSet = FindByKey(rankSets, key);
                if (rankSet == null) continue;
                rankSet.isExpanded = EditorGUILayout.Foldout(rankSet.isExpanded, $"{title} · {key}", true);
                if (!rankSet.isExpanded) continue;

                using var indent = new EditorGUI.IndentLevelScope();
                var curves = rankSet.FindPropertyRelative("curves");
                for (int rank = 0; rank < curves.arraySize; rank++)
                    DrawCurve(curves.GetArrayElementAtIndex(rank), $"Bậc {rank + 1}");
            }
        }

        private static void DrawCurve(SerializedProperty curve, string title)
        {
            curve.isExpanded = EditorGUILayout.Foldout(curve.isExpanded, title, true);
            if (!curve.isExpanded) return;

            using var indent = new EditorGUI.IndentLevelScope();
            var points = curve.FindPropertyRelative("points");
            if (points.arraySize == 0)
            {
                var constant = curve.FindPropertyRelative("constant");
                DrawDouble(constant, new GUIContent("Giá trị cố định"));
                if (GUILayout.Button("Dùng mốc theo cấp"))
                {
                    points.arraySize = 2;
                    WritePoint(points.GetArrayElementAtIndex(0), MinLevel, constant.doubleValue, 0);
                    WritePoint(points.GetArrayElementAtIndex(1), MaxLevel, constant.doubleValue, 0);
                }
                return;
            }

            if (points.arraySize < 2)
                EditorGUILayout.HelpBox("Bảng theo cấp cần ít nhất 2 mốc.", MessageType.Warning);
            if (!HasOrderedLevels(points))
                EditorGUILayout.HelpBox("Cấp phải tăng dần và mỗi cấp chỉ có một mốc.", MessageType.Warning);

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Cấp", GUILayout.Width(50));
                GUILayout.Label("Giá trị");
                GUILayout.Label("Nội suy từ mốc trước", GUILayout.Width(125));
                GUILayout.Space(24);
            }

            int deleteIndex = -1;
            for (int i = 0; i < points.arraySize; i++)
            {
                using var row = new EditorGUILayout.HorizontalScope();
                var point = points.GetArrayElementAtIndex(i);
                var level = point.FindPropertyRelative("level");
                int min = i == 0 ? MinLevel : points.GetArrayElementAtIndex(i - 1).FindPropertyRelative("level").intValue + 1;
                int max = i == points.arraySize - 1 ? MaxLevel : points.GetArrayElementAtIndex(i + 1).FindPropertyRelative("level").intValue - 1;
                using (new EditorGUI.DisabledScope(min > max))
                {
                    EditorGUI.BeginChangeCheck();
                    int editedLevel = EditorGUILayout.DelayedIntField(level.intValue, GUILayout.Width(50));
                    if (EditorGUI.EndChangeCheck()) level.intValue = Mathf.Clamp(editedLevel, min, max);
                }

                DrawDouble(point.FindPropertyRelative("value"), GUIContent.none);
                var mode = point.FindPropertyRelative("mode");
                using (new EditorGUI.DisabledScope(i == 0))
                {
                    EditorGUI.BeginChangeCheck();
                    int editedMode = EditorGUILayout.Popup(mode.enumValueIndex, CurveModes, GUILayout.Width(125));
                    if (EditorGUI.EndChangeCheck()) mode.enumValueIndex = editedMode;
                }
                using (new EditorGUI.DisabledScope(points.arraySize <= 2))
                {
                    if (GUILayout.Button(new GUIContent("×", "Xóa mốc"), GUILayout.Width(24)))
                        deleteIndex = i;
                }
            }

            if (deleteIndex >= 0) points.DeleteArrayElementAtIndex(deleteIndex);
            if (HasOrderedLevels(points) && points.arraySize < MaxLevel && GUILayout.Button("Thêm mốc"))
                AddPoint(points);
        }

        private static bool HasOrderedLevels(SerializedProperty points)
        {
            int previous = MinLevel - 1;
            for (int i = 0; i < points.arraySize; i++)
            {
                int level = points.GetArrayElementAtIndex(i).FindPropertyRelative("level").intValue;
                if (level <= previous || level > MaxLevel) return false;
                previous = level;
            }
            return true;
        }

        private static void AddPoint(SerializedProperty points)
        {
            var curve = new PcNpcCurvePoint[points.arraySize];
            for (int i = 0; i < curve.Length; i++)
            {
                var point = points.GetArrayElementAtIndex(i);
                curve[i] = new PcNpcCurvePoint
                {
                    level = point.FindPropertyRelative("level").intValue,
                    value = point.FindPropertyRelative("value").doubleValue,
                    mode = (PcNpcCurveMode)point.FindPropertyRelative("mode").enumValueIndex
                };
            }

            int level = MinLevel;
            int index = 0;
            while (index < curve.Length && curve[index].level == level)
            {
                level++;
                index++;
            }
            int segmentIndex = curve.Length == 1 ? 0 : Mathf.Clamp(index, 1, curve.Length - 1);
            var mode = curve[segmentIndex].mode;
            double value = curve.Length == 1 ? curve[0].value : PcNpcCurve.EvaluateValue(level, 0, curve);
            points.InsertArrayElementAtIndex(index);
            WritePoint(points.GetArrayElementAtIndex(index), level, value, (int)mode);
        }

        private static void WritePoint(SerializedProperty point, int level, double value, int mode)
        {
            point.FindPropertyRelative("level").intValue = level;
            point.FindPropertyRelative("value").doubleValue = value;
            point.FindPropertyRelative("mode").enumValueIndex = mode;
        }

        private static void DrawDouble(SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginChangeCheck();
            double value = EditorGUILayout.DoubleField(label, property.doubleValue);
            if (EditorGUI.EndChangeCheck() && !double.IsNaN(value) && !double.IsInfinity(value))
                property.doubleValue = value;
        }
    }
}
