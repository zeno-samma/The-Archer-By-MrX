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
            return property.isExpanded ? lineHeight * 5f + spacing * 4f : lineHeight;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var type = property.FindPropertyRelative("statType");
            var statLabel = new GUIContent(EquipmentStatLabels.WithCode((StatType)type.intValue), label.tooltip);
            statLabel = EditorGUI.BeginProperty(position, statLabel, property);
            position.height = EditorGUIUtility.singleLineHeight;
            property.isExpanded = EditorGUI.Foldout(position, property.isExpanded, statLabel, true);
            if (property.isExpanded)
            {
                EditorGUI.indentLevel++;
                float lineStep = position.height + EditorGUIUtility.standardVerticalSpacing;
                position.y += lineStep;
                EquipmentStatLabels.DrawType(position, StatTypeLabel, type, fixedStat: true);

                position.y += lineStep;
                var min = position;
                position.y += lineStep;
                DrawRange(property, min, position, MinLabel, MaxLabel);

                position.y += lineStep;
                EditorGUI.PropertyField(position, property.FindPropertyRelative("isVisibleOnUI"), VisibleLabel);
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
            float min = ReadWholeUnits(configured.boolValue ? minProperty : legacy, type);
            float max = ReadWholeUnits(configured.boolValue ? maxProperty : legacy, type);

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

            minProperty.floatValue = EquipmentStatData.FromWholeUnits(type, min);
            maxProperty.floatValue = EquipmentStatData.FromWholeUnits(type, max);
            if (updateFallback || (!configured.boolValue && legacy.floatValue == 0f))
                legacy.floatValue = Mathf.Lerp(minProperty.floatValue, maxProperty.floatValue, 0.5f);
            configured.boolValue = true;
        }

        internal static float ReadWholeUnits(SerializedProperty property, StatType type) =>
            float.IsFinite(property.floatValue) ? EquipmentStatData.WholeUnits(type, property.floatValue) : 0f;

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
}
