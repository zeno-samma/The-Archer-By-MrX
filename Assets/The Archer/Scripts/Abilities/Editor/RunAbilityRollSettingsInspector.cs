using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace MrX.Abilities
{
    [CustomEditor(typeof(RunAbilityRollSettings)), CanEditMultipleObjects]
    internal sealed class RunAbilityRollSettingsInspector : Editor
    {
        private static readonly string[] RarityFields =
        {
            "commonWeight", "rareWeight", "mysticWeight", "legendaryWeight", "applyRarityBonus"
        };

        private static readonly string[] OfferFields =
        {
            "choiceCount", "useEndgameFallback", "allowRepeatAtMaxLevel", "excludedAbilities"
        };

        private static readonly string[] ExclusiveGroupFields = { "exclusiveAbilityGroups" };

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawFields("Rarity Weights · Trọng số phẩm chất", RarityFields);
            EditorGUILayout.Space();
            DrawFields("Offers · Bảng chọn kỹ năng", OfferFields);
            EditorGUILayout.Space();
            DrawFields("Exclusive Groups · Giới hạn kỹ năng cùng nhóm", ExclusiveGroupFields);
            EditorGUILayout.HelpBox("Thêm nhóm để mỗi run chỉ nhận một kỹ năng trong danh sách. Để thẻ nâng cấp riêng xuất hiện đúng dòng, đặt kỹ năng gốc trong Prerequisites của thẻ nâng cấp.", MessageType.Info);
            serializedObject.ApplyModifiedProperties();
        }

        private void DrawFields(string heading, string[] fields)
        {
            EditorGUILayout.LabelField(heading, EditorStyles.boldLabel);
            foreach (string fieldName in fields)
            {
                var property = serializedObject.FindProperty(fieldName);
                var field = typeof(RunAbilityRollSettings).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
                var label = new GUIContent(field.GetCustomAttribute<InspectorNameAttribute>().displayName, property.tooltip);
                if (property.isArray)
                {
                    EditorGUILayout.PropertyField(property, label, true);
                }
                else
                {
                    EditorGUILayout.LabelField(label, EditorStyles.wordWrappedLabel);
                    EditorGUILayout.PropertyField(property, GUIContent.none);
                }
            }
        }
    }

    [CustomPropertyDrawer(typeof(RunAbilityRollSettings.ExclusiveAbilityGroup))]
    internal sealed class ExclusiveAbilityGroupDrawer : PropertyDrawer
    {
        private static readonly GUIContent GroupNameLabel = new GUIContent("groupName · Tên nhóm");
        private static readonly GUIContent EnabledLabel = new GUIContent("enabled · Áp dụng");
        private static readonly GUIContent MembersLabel = new GUIContent("members · Kỹ năng chỉ chọn một");

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float line = EditorGUIUtility.singleLineHeight;
            if (!property.isExpanded) return line;

            return 3 * (line + EditorGUIUtility.standardVerticalSpacing) +
                EditorGUI.GetPropertyHeight(property.FindPropertyRelative("members"), MembersLabel, true);
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var name = property.FindPropertyRelative("groupName");
            var enabled = property.FindPropertyRelative("enabled");
            var members = property.FindPropertyRelative("members");
            var groupLabel = !name.hasMultipleDifferentValues && !string.IsNullOrWhiteSpace(name.stringValue)
                ? new GUIContent(name.stringValue)
                : label;

            EditorGUI.BeginProperty(position, label, property);
            var row = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            property.isExpanded = EditorGUI.Foldout(row, property.isExpanded, groupLabel, true);
            if (property.isExpanded)
            {
                EditorGUI.indentLevel++;
                float step = row.height + EditorGUIUtility.standardVerticalSpacing;
                row.y += step;
                EditorGUI.PropertyField(row, name, GroupNameLabel);
                row.y += step;
                EditorGUI.PropertyField(row, enabled, EnabledLabel);
                row.y += step;
                row.height = EditorGUI.GetPropertyHeight(members, MembersLabel, true);
                EditorGUI.PropertyField(row, members, MembersLabel, true);
                EditorGUI.indentLevel--;
            }
            EditorGUI.EndProperty();
        }
    }
}
