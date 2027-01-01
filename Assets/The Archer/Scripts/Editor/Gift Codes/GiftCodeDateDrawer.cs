using System;
using MrX.GiftCodes;
using UnityEditor;
using UnityEngine;

namespace MrX.EditorTools
{
    /// <summary>One row of numbers in UTC, and below it the same moment on this computer's clock.</summary>
    [CustomPropertyDrawer(typeof(GiftCodeDate))]
    internal sealed class GiftCodeDateDrawer : PropertyDrawer
    {
        private static readonly string[] Parts = { "day", "month", "year", "hour", "minute" };

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) =>
            EditorGUIUtility.singleLineHeight * 4f + EditorGUIUtility.standardVerticalSpacing * 3f;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            float line = EditorGUIUtility.singleLineHeight, step = line + EditorGUIUtility.standardVerticalSpacing;
            EditorGUI.LabelField(new Rect(position.x, position.y, position.width, line), label);

            var row = EditorGUI.IndentedRect(new Rect(position.x, position.y + step, position.width, line));
            int previousIndent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;
            float width = (row.width - 4f * (Parts.Length - 1)) / Parts.Length;
            for (int i = 0; i < Parts.Length; i++)
            {
                var part = property.FindPropertyRelative(Parts[i]);
                var cell = new Rect(row.x + i * (width + 4f), row.y, width, line);
                GUI.Label(cell, BilingualFields.Label(typeof(GiftCodeDate), part), EditorStyles.miniLabel);
                cell.y += step - 4f;
                EditorGUI.BeginProperty(cell, GUIContent.none, part);
                EditorGUI.BeginChangeCheck();
                int value = EditorGUI.DelayedIntField(cell, part.intValue);
                if (EditorGUI.EndChangeCheck()) part.intValue = value;
                EditorGUI.EndProperty();
            }

            bool valid = TryRead(property, out var utc);
            var style = new GUIStyle(EditorStyles.miniLabel);
            if (!valid) style.normal.textColor = new Color(.9f, .3f, .2f);
            GUI.Label(new Rect(row.x, row.y + step * 2f - 2f, row.width, line), valid
                ? $"Trên máy này là {utc.ToLocalTime():HH:mm dd/MM/yyyy}. Điện thoại hiện theo múi giờ của từng người."
                : "Ngày giờ này không tồn tại, mã sẽ không dùng được.", style);
            EditorGUI.indentLevel = previousIndent;
        }

        private static bool TryRead(SerializedProperty property, out DateTime utc)
        {
            var date = JsonUtility.FromJson<GiftCodeDate>(string.Format("{{\"day\":{0},\"month\":{1},\"year\":{2},\"hour\":{3},\"minute\":{4}}}",
                Array.ConvertAll(Parts, part => (object)property.FindPropertyRelative(part).intValue)));
            return date.TryGetUtc(out utc);
        }
    }
}
