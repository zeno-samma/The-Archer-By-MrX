using MrX.Armory;
using UnityEditor;
using UnityEngine;

namespace MrX.EditorTools
{
    [CustomPropertyDrawer(typeof(EquipmentStatData))]
    internal sealed class EquipmentStatDataDrawer : PropertyDrawer
    {
        private static readonly GUIContent StatTypeLabel = EquipmentInspectorLabels.WithCode("Loại chỉ số", "statType");
        private static readonly GUIContent MinLabel = EquipmentInspectorLabels.WithCode("Tối thiểu", "minValue",
            "Chỉ số cơ bản thấp nhất trước khi cộng cường hóa.");
        private static readonly GUIContent MaxLabel = EquipmentInspectorLabels.WithCode("Tối đa", "maxValue",
            "Chỉ số cơ bản cao nhất trước khi cộng cường hóa.");
        private static readonly GUIContent VisibleLabel = EquipmentInspectorLabels.WithCode("Hiện UI", "isVisibleOnUI",
            "Hiển thị chỉ số trong giao diện trang bị.");

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float lineHeight = EditorGUIUtility.singleLineHeight;
            float spacing = EditorGUIUtility.standardVerticalSpacing;
            int lines = property.isExpanded ? 5 + (EquipmentRecoveryIntervalDrawer.HasInterval(property) ? 1 : 0) : 1;
            return lineHeight * lines + spacing * (lines - 1);
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var type = property.FindPropertyRelative("statType");
            var statLabel = new GUIContent(EquipmentStatLabels.WithCode((StatType)type.intValue), label.tooltip);
            bool hasInterval = EquipmentRecoveryIntervalDrawer.HasInterval(property);
            statLabel = EditorGUI.BeginProperty(position, statLabel, property);
            position.height = EditorGUIUtility.singleLineHeight;
            property.isExpanded = EditorGUI.Foldout(position, property.isExpanded, statLabel, true);
            if (property.isExpanded)
            {
                EditorGUI.indentLevel++;
                float lineStep = position.height + EditorGUIUtility.standardVerticalSpacing;
                using var column = BilingualFields.LabelsFor(position, StatTypeLabel, MinLabel, MaxLabel, VisibleLabel);
                position.y += lineStep;
                EquipmentStatLabels.DrawType(position, StatTypeLabel, type, fixedStat: true);

                position.y += lineStep;
                var min = position;
                position.y += lineStep;
                DrawRange(property, min, position, MinLabel, MaxLabel);

                position.y += lineStep;
                EditorGUI.PropertyField(position, property.FindPropertyRelative("isVisibleOnUI"), VisibleLabel);
                if (hasInterval && EquipmentRecoveryIntervalDrawer.HasInterval(property))
                {
                    position.y += lineStep;
                    EquipmentRecoveryIntervalDrawer.Draw(position, property);
                }
                EditorGUI.indentLevel--;
            }
            EditorGUI.EndProperty();
        }

        internal static void DrawRange(SerializedProperty property, Rect minRect, Rect maxRect,
            GUIContent minLabel, GUIContent maxLabel, bool updateFallback = false)
        {
            var configured = property.FindPropertyRelative("hasRollRange");
            var legacy = property.FindPropertyRelative("value");
            var minProperty = property.FindPropertyRelative("minValue");
            var maxProperty = property.FindPropertyRelative("maxValue");
            var type = (StatType)property.FindPropertyRelative("statType").intValue;
            float min = ReadDisplayUnits(configured.boolValue ? minProperty : legacy, type);
            float max = ReadDisplayUnits(configured.boolValue ? maxProperty : legacy, type);

            EditorGUI.BeginChangeCheck();
            int newMin = DrawWholeUnitField(minRect, minLabel, type, min);
            bool minChanged = EditorGUI.EndChangeCheck();

            EditorGUI.BeginChangeCheck();
            int newMax = DrawWholeUnitField(maxRect, maxLabel, type, max);
            bool maxChanged = EditorGUI.EndChangeCheck();

            if (!minChanged && !maxChanged) return;
            if (minChanged) min = newMin;
            if (maxChanged) max = newMax;
            if (minChanged) max = Mathf.Max(min, max);
            else min = Mathf.Min(min, max);

            minProperty.floatValue = EquipmentStatData.FromDisplayUnits(type, min);
            maxProperty.floatValue = EquipmentStatData.FromDisplayUnits(type, max);
            if (updateFallback || (!configured.boolValue && legacy.floatValue == 0f))
                legacy.floatValue = Mathf.Lerp(minProperty.floatValue, maxProperty.floatValue, 0.5f);
            configured.boolValue = true;
        }

        internal static float ReadDisplayUnits(SerializedProperty property, StatType type) =>
            float.IsFinite(property.floatValue) ? EquipmentStatData.ToDisplayUnits(type, property.floatValue) : 0f;

        internal static int DrawWholeUnitField(Rect rect, GUIContent label, StatType type, float units)
        {
            if (EquipmentStatData.UsesPercentUnits(type))
            {
                const float suffixWidth = 16f;
                using (new EditorGUI.IndentLevelScope(-EditorGUI.indentLevel))
                    EditorGUI.LabelField(new Rect(rect.xMax - suffixWidth + 2f, rect.y, suffixWidth, rect.height), "%");
                rect.width -= suffixWidth;
            }
            return EditorGUI.DelayedIntField(rect, label, Mathf.RoundToInt(units));
        }
    }

    internal static class EquipmentRecoveryIntervalDrawer
    {
        private static readonly GUIContent IntervalLabel = EquipmentInspectorLabels.WithCode("Chu kỳ hồi (giây)", "recoveryIntervalSeconds",
            $"Thời gian giữa hai lần hồi. Mặc định {EquipmentStatData.DefaultRecoveryIntervalSeconds} giây.");
        private static readonly GUIContent EnhancementIntervalLabel = EquipmentInspectorLabels.WithCode("Chu kỳ hồi (giây, 0 để giữ)", "recoveryIntervalSeconds",
            $"Nhập 0 để giữ chu kỳ hiện tại, hoặc dùng {EquipmentStatData.DefaultRecoveryIntervalSeconds} giây nếu chưa có chỉ số này.");

        internal static float RowStep => EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;

        internal static bool HasInterval(SerializedProperty stat) =>
            EquipmentStatData.IsPeriodicRecovery((StatType)stat.FindPropertyRelative("statType").intValue);

        internal static void Draw(Rect row, SerializedProperty stat, bool allowInheritance = false)
        {
            var interval = stat.FindPropertyRelative("recoveryIntervalSeconds");
            var label = EditorGUI.BeginProperty(row, allowInheritance ? EnhancementIntervalLabel : IntervalLabel, interval);
            int minimum = allowInheritance ? 0 : 1;
            int display = interval.intValue > 0 || allowInheritance
                ? Mathf.Max(minimum, interval.intValue) : EquipmentStatData.DefaultRecoveryIntervalSeconds;
            bool wasMixed = EditorGUI.showMixedValue;
            EditorGUI.showMixedValue = interval.hasMultipleDifferentValues;
            EditorGUI.BeginChangeCheck();
            int value = EditorGUI.DelayedIntField(row, label, display);
            if (EditorGUI.EndChangeCheck()) interval.intValue = Mathf.Max(minimum, value);
            EditorGUI.showMixedValue = wasMixed;
            EditorGUI.EndProperty();
        }
    }

    [CustomPropertyDrawer(typeof(EquipmentBonusMilestone))]
    internal sealed class EquipmentBonusMilestoneDrawer : PropertyDrawer
    {
        private static readonly GUIContent CountLabel = EquipmentInspectorLabels.WithCode("Số món / cấp yêu cầu", "requiredCount");
        private static readonly GUIContent TypeLabel = EquipmentInspectorLabels.WithCode("Chỉ số", "statType");
        private static readonly GUIContent AmountLabel = EquipmentInspectorLabels.WithCode("Giá trị", "amount");

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) =>
            EditorGUIUtility.singleLineHeight + (property.isExpanded ?
                (EquipmentRecoveryIntervalDrawer.HasInterval(property) ? 4 : 3) * EquipmentRecoveryIntervalDrawer.RowStep : 0f);

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var typeProperty = property.FindPropertyRelative("statType");
            bool hasInterval = EquipmentRecoveryIntervalDrawer.HasInterval(property);
            var title = new GUIContent(EquipmentStatLabels.WithCode((StatType)typeProperty.intValue), label.tooltip);
            EditorGUI.BeginProperty(position, title, property);
            position.height = EditorGUIUtility.singleLineHeight;
            property.isExpanded = EditorGUI.Foldout(position, property.isExpanded, title, true);
            if (property.isExpanded)
            {
                using var indent = new EditorGUI.IndentLevelScope();
                using var column = BilingualFields.LabelsFor(position, CountLabel, TypeLabel, AmountLabel);
                position.y += EquipmentRecoveryIntervalDrawer.RowStep;
                EditorGUI.PropertyField(position, property.FindPropertyRelative("requiredCount"), CountLabel);
                position.y += EquipmentRecoveryIntervalDrawer.RowStep;
                var type = EquipmentStatLabels.DrawType(position, TypeLabel, typeProperty, fixedStat: true);
                position.y += EquipmentRecoveryIntervalDrawer.RowStep;
                var amount = property.FindPropertyRelative("amount");
                bool isPeriodic = EquipmentStatData.IsPeriodicRecovery(type);
                if (isPeriodic)
                {
                    var valueLabel = EditorGUI.BeginProperty(position, AmountLabel, amount);
                    float units = EquipmentStatDataDrawer.ReadDisplayUnits(amount, type);
                    EditorGUI.BeginChangeCheck();
                    int value = EquipmentStatDataDrawer.DrawWholeUnitField(position, valueLabel, type, units);
                    if (EditorGUI.EndChangeCheck()) amount.floatValue = value;
                    EditorGUI.EndProperty();
                }
                else EditorGUI.PropertyField(position, amount, AmountLabel);
                if (hasInterval && isPeriodic)
                {
                    position.y += EquipmentRecoveryIntervalDrawer.RowStep;
                    EquipmentRecoveryIntervalDrawer.Draw(position, property);
                }
            }
            EditorGUI.EndProperty();
        }
    }
}
