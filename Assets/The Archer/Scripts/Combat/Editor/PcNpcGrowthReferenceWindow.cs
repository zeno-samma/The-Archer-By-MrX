using System;
using UnityEditor;
using UnityEngine;
using Entry = MrX.Combat.PcNpcGrowthReference.Entry;

namespace MrX.Combat
{
    public sealed class PcNpcGrowthReferenceWindow : EditorWindow
    {
        private const string TablePath = "Assets/The Archer/Scriptables/Combat/PC NPC Growth Reference.json";

        private static readonly string[] StatNames =
        {
            "Sinh lực tối đa", "Hồi sinh lực (giá trị gốc)", "Điểm đánh trúng", "Điểm phòng thủ",
            "Sát thương tối thiểu", "Sát thương tối đa",
            "Kháng Vật", "Kháng Độc", "Kháng Băng", "Kháng Hỏa", "Kháng Lôi",
            "Ngoại công Vật", "Ngoại công Độc", "Ngoại công Băng", "Ngoại công Hỏa", "Ngoại công Lôi",
            "Nội công Vật", "Nội công Độc", "Nội công Băng", "Nội công Hỏa", "Nội công Lôi"
        };

        private PcNpcGrowthReference table;
        private Entry[] bosses, enemies;
        private string[] bossLabels, enemyLabels;
        private bool showBosses = true;
        private int selected;
        private int level, element;
        private Vector2 scroll;

        [MenuItem("Tools/MrX Studio/Combat/Tra cứu tăng trưởng quái và boss")]
        private static void OpenFromTools() => global::MrX.EditorTools.ArcBornToolUsage.Run(Open);
        private static void Open()
        {
            var window = GetWindow<PcNpcGrowthReferenceWindow>();
            window.titleContent = new GUIContent("Tăng trưởng NPC");
            window.minSize = new Vector2(675, 390);
        }

        private void OnEnable()
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(TablePath);
            table = asset == null ? null : JsonUtility.FromJson<PcNpcGrowthReference>(asset.text);
            if (table?.entries == null || table.entries.Length == 0) return;

            bosses = Array.FindAll(table.entries, entry => entry.boss);
            enemies = Array.FindAll(table.entries, entry => !entry.boss);
            bossLabels = Array.ConvertAll(bosses, FormatEntry);
            enemyLabels = Array.ConvertAll(enemies, FormatEntry);
            Select(bosses[0]);
        }

        private static string FormatEntry(Entry entry) =>
            $"Bậc {entry.tier} · {entry.name} · NPC {entry.id}";

        private void Select(Entry entry)
        {
            level = entry.spawnLevel;
            element = entry.previewSeries;
        }

        private void OnGUI()
        {
            if (table == null || bosses == null || enemies == null)
            {
                EditorGUILayout.HelpBox("Thiếu bảng tham chiếu chỉ số NPC.", MessageType.Error);
                return;
            }

            EditorGUILayout.HelpBox("Chỉ số nền Kiếm Thế để đối chiếu khi cân bằng ArcBorn.", MessageType.Info);
            bool displayBosses = GUILayout.Toolbar(showBosses ? 0 : 1, new[] { "Boss", "Quái thường" }) == 0;
            var entries = displayBosses ? bosses : enemies;
            if (displayBosses != showBosses)
            {
                selected = 0;
                showBosses = displayBosses;
                Select(entries[selected]);
            }

            EditorGUI.BeginChangeCheck();
            selected = EditorGUILayout.Popup("NPC tham chiếu", selected, showBosses ? bossLabels : enemyLabels);
            var entry = entries[selected];
            if (EditorGUI.EndChangeCheck()) Select(entry);

            EditorGUILayout.LabelField("Hồ sơ chỉ số", $"{entry.preset} · Cấp sinh {entry.spawnLevel}");
            element = EditorGUILayout.Popup("Hệ xem trước", element, table.series);
            level = EditorGUILayout.IntSlider("Cấp xem trước", level, table.minLevel, table.maxLevel);

            using (new EditorGUILayout.HorizontalScope())
            {
                DrawHeader("Chỉ số", GUILayout.MinWidth(200), GUILayout.ExpandWidth(true));
                DrawHeader("Cấp 1", GUILayout.Width(100));
                DrawHeader("Cấp sinh", GUILayout.Width(100));
                DrawHeader($"Cấp {level}", GUILayout.Width(100));
                DrawHeader("Tăng cấp kế", GUILayout.Width(110));
            }

            scroll = EditorGUILayout.BeginScrollView(scroll);
            for (int i = 0; i < table.statKeys.Length; i++)
            {
                int atLevel = table.Value(entry, i, element, level);
                string increase = level < table.maxLevel
                    ? (table.Value(entry, i, element, level + 1) - atLevel).ToString("+0;-0;0")
                    : "—";
                using (new EditorGUILayout.HorizontalScope(i % 2 == 0 ? EditorStyles.helpBox : GUIStyle.none))
                {
                    string name = i < StatNames.Length ? StatNames[i] : table.statKeys[i];
                    EditorGUILayout.LabelField(new GUIContent(name, table.statKeys[i]), GUILayout.MinWidth(192),
                        GUILayout.ExpandWidth(true));
                    DrawValue(table.Value(entry, i, element, table.minLevel).ToString("N0"), 100);
                    DrawValue(table.Value(entry, i, element, entry.spawnLevel).ToString("N0"), 100);
                    DrawValue(atLevel.ToString("N0"), 100);
                    DrawValue(increase, 100);
                }
            }
            EditorGUILayout.EndScrollView();
        }

        private static void DrawHeader(string title, params GUILayoutOption[] options) =>
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel, options);

        private static void DrawValue(string value, int width) =>
            EditorGUILayout.SelectableLabel(value, GUILayout.Width(width), GUILayout.Height(EditorGUIUtility.singleLineHeight));
    }
}
