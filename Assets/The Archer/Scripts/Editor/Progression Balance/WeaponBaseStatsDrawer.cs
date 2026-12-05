using MrX.Weapon;
using UnityEditor;
using UnityEngine;

namespace MrX.EditorTools
{
    [CustomPropertyDrawer(typeof(WeaponBaseStats))]
    internal sealed class WeaponBaseStatsDrawer : PropertyDrawer
    {
        private static readonly GUIContent EnabledLabel = new("Dùng chỉ số cơ bản riêng");
        private static readonly GUIContent AdditionalLabel = new("Chỉ số cơ bản bổ sung");

        private static float Line => EditorGUIUtility.singleLineHeight;
        private static float Gap => EditorGUIUtility.standardVerticalSpacing;

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float height = 2 * Line + Gap;
            if (!property.FindPropertyRelative("enabled").boolValue) return height;
            var additional = property.FindPropertyRelative("additionalStats");
            return height + 4 * (Line + Gap) + Gap + EditorGUI.GetPropertyHeight(additional, AdditionalLabel, true);
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            var row = new Rect(position.x, position.y, position.width, Line);
            EditorGUI.LabelField(row, label, EditorStyles.boldLabel);
            row.y += Line + Gap;
            var enabled = property.FindPropertyRelative("enabled");
            EditorGUI.PropertyField(row, enabled, EnabledLabel);
            if (enabled.boolValue)
            {
                row.y += Line + Gap;
                Split(row, out _, out var min, out var max);
                EditorGUI.LabelField(min, "Min", EditorStyles.miniBoldLabel);
                EditorGUI.LabelField(max, "Max", EditorStyles.miniBoldLabel);
                row.y += Line + Gap;
                DrawRange(row, property.FindPropertyRelative("physicalAttack"), "Vật công", StatType.Damage);
                row.y += Line + Gap;
                DrawRange(row, property.FindPropertyRelative("hitRating"), "Điểm đánh trúng", StatType.Accuracy);
                row.y += Line + Gap;
                DrawRange(row, property.FindPropertyRelative("maximumLife"), "Sinh lực tối đa", StatType.HP);
                row.y += Line + Gap;
                var additional = property.FindPropertyRelative("additionalStats");
                row.height = EditorGUI.GetPropertyHeight(additional, AdditionalLabel, true);
                EditorGUI.PropertyField(row, additional, AdditionalLabel, true);
            }
            EditorGUI.EndProperty();
        }

        private static void DrawRange(Rect row, SerializedProperty property, string label, StatType type)
        {
            Split(row, out var name, out var min, out var max);
            EditorGUI.LabelField(name, label);
            using (new EditorGUI.IndentLevelScope(-EditorGUI.indentLevel))
            {
                var low = property.FindPropertyRelative("min");
                var high = property.FindPropertyRelative("max");
                float lowValue = EquipmentStatDataDrawer.ReadWholeUnits(low, type);
                float highValue = EquipmentStatDataDrawer.ReadWholeUnits(high, type);
                EditorGUI.BeginChangeCheck();
                int newMin = EquipmentStatDataDrawer.DrawWholeUnitField(min, GUIContent.none, type, lowValue);
                if (EditorGUI.EndChangeCheck())
                {
                    lowValue = low.floatValue = Mathf.Max(0, newMin);
                    highValue = high.floatValue = Mathf.Max(lowValue, highValue);
                }

                EditorGUI.BeginChangeCheck();
                int newMax = EquipmentStatDataDrawer.DrawWholeUnitField(max, GUIContent.none, type, highValue);
                if (EditorGUI.EndChangeCheck())
                {
                    high.floatValue = Mathf.Max(0, newMax);
                    low.floatValue = Mathf.Min(lowValue, high.floatValue);
                }
            }
        }

        private static void Split(Rect row, out Rect name, out Rect min, out Rect max)
        {
            const float gap = 5f;
            float nameWidth = Mathf.Min(EditorGUIUtility.labelWidth, row.width * .5f);
            float numberWidth = (row.width - nameWidth - gap) / 2f;
            name = new Rect(row.x, row.y, nameWidth, row.height);
            min = new Rect(name.xMax, row.y, numberWidth, row.height);
            max = new Rect(min.xMax + gap, row.y, numberWidth, row.height);
        }
    }
}
