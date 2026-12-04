using MrX.Armory;
using UnityEditor;
using UnityEngine;

namespace MrX.EditorTools
{
    [CustomPropertyDrawer(typeof(EquipmentStatData))]
    internal sealed class EquipmentStatDataDrawer : PropertyDrawer
    {
        private static readonly GUIContent MinLabel = new("Min", "Chỉ số cơ bản thấp nhất trước khi cộng cường hóa.");
        private static readonly GUIContent MaxLabel = new("Max", "Chỉ số cơ bản cao nhất trước khi cộng cường hóa.");

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float lineHeight = EditorGUIUtility.singleLineHeight;
            float spacing = EditorGUIUtility.standardVerticalSpacing;
            return property.isExpanded ? lineHeight * 5f + spacing * 4f : lineHeight;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            label = EditorGUI.BeginProperty(position, label, property);
            position.height = EditorGUIUtility.singleLineHeight;
            property.isExpanded = EditorGUI.Foldout(position, property.isExpanded, label, true);
            if (property.isExpanded)
            {
                EditorGUI.indentLevel++;
                float lineStep = position.height + EditorGUIUtility.standardVerticalSpacing;
                position.y += lineStep;
                EditorGUI.PropertyField(position, property.FindPropertyRelative("statType"));

                position.y += lineStep;
                var min = position;
                position.y += lineStep;
                DrawRange(property, min, position, MinLabel, MaxLabel);

                position.y += lineStep;
                EditorGUI.PropertyField(position, property.FindPropertyRelative("isVisibleOnUI"));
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
            float min = configured.boolValue ? minProperty.floatValue : legacy.floatValue;
            float max = configured.boolValue ? maxProperty.floatValue : legacy.floatValue;

            EditorGUI.BeginChangeCheck();
            min = EditorGUI.DelayedFloatField(minRect, minLabel, min);
            bool minChanged = EditorGUI.EndChangeCheck();

            EditorGUI.BeginChangeCheck();
            max = EditorGUI.DelayedFloatField(maxRect, maxLabel, max);
            bool maxChanged = EditorGUI.EndChangeCheck();

            if ((!minChanged && !maxChanged) || !float.IsFinite(min) || !float.IsFinite(max)) return;
            if (minChanged) max = Mathf.Max(min, max);
            else min = Mathf.Min(min, max);

            minProperty.floatValue = min;
            maxProperty.floatValue = max;
            if (updateFallback || (!configured.boolValue && legacy.floatValue == 0f))
                legacy.floatValue = Mathf.Lerp(min, max, 0.5f);
            configured.boolValue = true;
        }
    }
}
