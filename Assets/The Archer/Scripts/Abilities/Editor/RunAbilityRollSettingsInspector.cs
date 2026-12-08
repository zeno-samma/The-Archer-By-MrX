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

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawFields("Rarity Weights · Trọng số phẩm chất", RarityFields);
            EditorGUILayout.Space();
            DrawFields("Offers · Bảng chọn kỹ năng", OfferFields);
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
}
