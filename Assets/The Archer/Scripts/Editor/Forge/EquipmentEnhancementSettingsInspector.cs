using MrX.Armory;
using UnityEditor;
using UnityEngine;
using static MrX.EditorTools.EquipmentInspectorLabels;

namespace MrX.EditorTools
{
    [CustomEditor(typeof(EquipmentEnhancementSettings))]
    internal sealed class EquipmentEnhancementSettingsInspector : Editor
    {
        private static readonly string[] ItemTypeLabels =
        {
            "Vũ khí", "Áo giáp", "Mũ", "Nhẫn", "Dây chuyền", "Giày", "Phù",
            "Giáp tay", "Bội", "Thắt lưng"
        };
        private bool showFormula;

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawFormula();
            DrawRules();

            var levels = serializedObject.FindProperty("levels");
            if (OpenTable(levels, "Giá trị theo mốc", 16))
            {
                var enhance = WithCode("Cường hóa", "enhanceValue", "Giá trị gốc lấy ở cấp muốn nâng tới.");
                var strengthen = WithCode("Gia công", "strengthenValue",
                    "Khoản trừ lấy ở cấp đang có khi Cost nhận strengthened = true.");
                DrawColumnHeadings("Level · Mốc đích / hiện tại", enhance, strengthen);
                for (int i = 0; i < levels.arraySize; i++)
                {
                    var row = levels.GetArrayElementAtIndex(i);
                    DrawPair($"+{i + 1}", row.FindPropertyRelative("enhanceValue"), enhance,
                        row.FindPropertyRelative("strengthenValue"), strengthen);
                }
            }

            var rates = serializedObject.FindProperty("itemTypeRates");
            if (OpenTable(rates, "Hệ số loại trang bị (%)", ItemTypeLabels.Length,
                "100 = ×1, 150 = ×1,5 và 400 = ×4. Hệ số nhân vào giá trị làm căn cứ tính cả phí vàng và chuẩn Đá cường hoá."))
                for (int i = 0; i < rates.arraySize; i++)
                    EditorGUILayout.PropertyField(rates.GetArrayElementAtIndex(i),
                        WithCode(ItemTypeLabels[i], ((ItemType)i).ToString()));

            var stones = serializedObject.FindProperty("stoneValues");
            if (OpenTable(stones, "Giá trị Đá cường hoá", 12,
                "GetStoneValue lấy số điểm của một viên. Tổng giá trị bằng số lượng từng loại nhân giá trị từng viên rồi cộng lại."))
            {
                var normal = WithCode("Thường", "normal", "Giá trị của một viên Đá cường hoá thường.");
                var bound = WithCode("Khóa", "bound",
                    "Giá trị của một viên Đá cường hoá khóa. Thành công có dùng loại này sẽ khóa trang bị.");
                DrawColumnHeadings("Stone Level · Cấp Đá cường hoá", normal, bound);
                for (int i = 0; i < stones.arraySize; i++)
                {
                    var row = stones.GetArrayElementAtIndex(i);
                    DrawPair($"Level {i + 1} · Cấp {i + 1}", row.FindPropertyRelative("normal"), normal,
                        row.FindPropertyRelative("bound"), bound);
                }
            }

            var caps = serializedObject.FindProperty("tierCaps");
            if (OpenTable(caps, "Trần theo bậc trang bị", 10,
                "LevelCap tra trần theo bậc trang bị. MaximumLevel áp dụng mức thấp hơn giữa trần này và cấp đã khai báo trên món."))
                for (int i = 0; i < caps.arraySize; i++)
                    EditorGUILayout.PropertyField(caps.GetArrayElementAtIndex(i), new GUIContent($"Tier {i + 1} · Bậc {i + 1}"));

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawFormula()
        {
            showFormula = EditorGUILayout.Foldout(showFormula, "Cost, CheckChance · Cách tính cường hóa", true);
            if (!showFormula) return;

            EditorGUILayout.HelpBox(
                "Cost lấy giá trị mốc đích (enhanceValue), trừ giá trị gia công của mốc đang có (strengthenValue) nếu đã gia công, rồi nhân hệ số loại (itemTypeRates). Luồng cường hóa hiện tại dùng strengthened = false.\n\n" +
                "Phí vàng = làm tròn xuống (giá trị sau hệ số × phần trăm tính phí × tỷ giá). Chuẩn Đá cường hoá = phần giá trị còn lại sau khi tách phần tính phí, trước khi áp dụng tỷ giá.\n\n" +
                "CheckChance lấy tổng giá trị Đá cường hoá × 100 / chuẩn Đá cường hoá, làm tròn xuống thành tỷ lệ thô (rawChance). Tỷ lệ dùng để quay (chance) tối đa 100%. TryUpgrade trừ phí và đá khi thực hiện lượt hợp lệ. Khi trượt, trang bị giữ cấp hiện tại.\n\n" +
                "Ở cấu hình gốc, áo +0 → +1 có giá trị 400, phí 40 vàng và chuẩn Đá cường hoá 360. Một Đá cường hoá cấp 1 có giá trị 100 nên tỷ lệ thành công là 27%.",
                MessageType.Info);
        }

        private void DrawRules()
        {
            float previousWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = Mathf.Max(previousWidth, Mathf.Min(375f, EditorGUIUtility.currentViewWidth * .58f));
            try
            {
                DrawField("feePercent", "Phần trăm tính phí",
                    "10 tách 10% giá trị sau hệ số để tính phí vàng và giữ 90% làm chuẩn Đá cường hoá.");
                DrawField("exchangeRatePercent", "Tỷ giá phí (%)",
                    "100 = ×1. Tỷ giá chỉ nhân vào phần tính phí vàng.");
                DrawField("minimumExchangeRatePercent", "Tỷ giá thấp nhất (%)",
                    "50 = ×0,5. Nếu tỷ giá phí thấp hơn mức này, dùng mức thấp nhất.");
                DrawField("maximumExchangeRatePercent", "Tỷ giá cao nhất (%)",
                    "200 = ×2. Nếu tỷ giá phí cao hơn mức này, dùng mức cao nhất.");
                DrawField("minimumChance", "Tỷ lệ tối thiểu để thử (%)",
                    "Chặn lượt có tỷ lệ thành công thấp hơn mức này trước khi trừ vàng và Đá cường hoá.");
                DrawField("guaranteedFromLevel", "Mốc đích cần 100%",
                    "12 yêu cầu đủ 100% khi nâng từ +11 lên +12 và ở mọi mốc đích cao hơn.");
                DrawField("excessChance", "Ngưỡng tỷ lệ thô dư đá (%)",
                    "So sánh với tỷ lệ chưa giới hạn ở 100%. Chỉ chặn nếu vượt cả ngưỡng này lẫn ngưỡng tổng giá trị dư đá.");
                DrawField("excessStoneValue", "Ngưỡng giá trị dư đá",
                    "So sánh với tổng giá trị Đá cường hoá đã chọn. Nếu bằng ngưỡng này, lượt thử không bị chặn vì dư đá.");
            }
            finally { EditorGUIUtility.labelWidth = previousWidth; }
        }

        private void DrawField(string field, string caption, string tooltip)
        {
            var property = serializedObject.FindProperty(field);
            var label = WithCode(caption, property.name, tooltip);
            if (EditorStyles.label.CalcSize(label).x <= EditorGUIUtility.labelWidth)
                EditorGUILayout.PropertyField(property, label);
            else
            {
                EditorGUILayout.LabelField(label);
                EditorGUILayout.PropertyField(property, GUIContent.none);
            }
        }

        private static bool OpenTable(SerializedProperty table, string caption, int expectedRows, string tooltip = null)
        {
            table.isExpanded = EditorGUILayout.Foldout(table.isExpanded, WithCode(caption, table.name, tooltip), true);
            if (!table.isExpanded) return false;
            if (table.arraySize == expectedRows) return true;
            EditorGUILayout.HelpBox($"Bảng cần có đúng {expectedRows} dòng để game đọc đúng vị trí.", MessageType.Error);
            return false;
        }

        private static void DrawColumnHeadings(string caption, GUIContent left, GUIContent right)
        {
            Rect fields = EditorGUI.PrefixLabel(EditorGUILayout.GetControlRect(), new GUIContent(caption), EditorStyles.miniBoldLabel);
            SplitFields(fields, out var leftField, out var rightField);
            EditorGUI.LabelField(leftField, left, EditorStyles.miniBoldLabel);
            EditorGUI.LabelField(rightField, right, EditorStyles.miniBoldLabel);
        }

        private static void DrawPair(string caption, SerializedProperty left, GUIContent leftLabel,
            SerializedProperty right, GUIContent rightLabel)
        {
            var label = new GUIContent(caption, $"{left.name} / {right.name}");
            Rect fields = EditorGUI.PrefixLabel(EditorGUILayout.GetControlRect(), label);
            SplitFields(fields, out var leftField, out var rightField);
            EditorGUI.PropertyField(leftField, left, new GUIContent(string.Empty, leftLabel.tooltip));
            EditorGUI.PropertyField(rightField, right, new GUIContent(string.Empty, rightLabel.tooltip));
        }

        private static void SplitFields(Rect fields, out Rect left, out Rect right)
        {
            const float gap = 6f;
            float width = (fields.width - gap) * .5f;
            left = new Rect(fields.x, fields.y, width, fields.height);
            right = new Rect(fields.x + width + gap, fields.y, width, fields.height);
        }
    }
}
