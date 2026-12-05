using MrX.Armory;
using UnityEditor;
using UnityEngine;

namespace MrX.EditorTools
{
    internal static class EquipmentStatRangeDrawer
    {
        internal static void DrawNonnegativeRange(Rect min, Rect max, SerializedProperty property, StatType type)
        {
            using (new EditorGUI.IndentLevelScope(-EditorGUI.indentLevel))
            {
                var low = property.FindPropertyRelative("min");
                var high = property.FindPropertyRelative("max");
                float lowValue = EquipmentStatDataDrawer.ReadDisplayUnits(low, type);
                float highValue = EquipmentStatDataDrawer.ReadDisplayUnits(high, type);
                int lowerLimit = type == StatType.MovementSpeed ? -100 : 0;
                EditorGUI.BeginChangeCheck();
                int newMin = EquipmentStatDataDrawer.DrawWholeUnitField(min, GUIContent.none, type, lowValue);
                if (EditorGUI.EndChangeCheck())
                {
                    lowValue = Mathf.Max(lowerLimit, newMin);
                    highValue = Mathf.Max(lowValue, highValue);
                    low.floatValue = EquipmentStatData.FromDisplayUnits(type, lowValue);
                    high.floatValue = EquipmentStatData.FromDisplayUnits(type, highValue);
                }

                EditorGUI.BeginChangeCheck();
                int newMax = EquipmentStatDataDrawer.DrawWholeUnitField(max, GUIContent.none, type, highValue);
                if (EditorGUI.EndChangeCheck())
                {
                    highValue = Mathf.Max(lowerLimit, newMax);
                    high.floatValue = EquipmentStatData.FromDisplayUnits(type, highValue);
                    low.floatValue = EquipmentStatData.FromDisplayUnits(type, Mathf.Min(lowValue, highValue));
                }
            }
        }
    }
}
