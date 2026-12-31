using MrX.Crafting;
using UnityEditor;
using UnityEngine;

namespace MrX.EditorTools
{
    internal static class EquipmentCraftingField
    {
        private static readonly GUIContent EnabledLabel =
            EquipmentInspectorLabels.WithCode("Bật công thức", nameof(CraftingRecipe.enabled));
        private static readonly GUIContent FragmentsLabel =
            EquipmentInspectorLabels.WithCode("Số mảnh cần", nameof(CraftingRecipe.requiredFragments));
        private static readonly GUIContent MaterialsLabel =
            EquipmentInspectorLabels.WithCode("Nguyên liệu", nameof(CraftingRecipe.materials));

        internal static void Draw(SerializedProperty recipe)
        {
            recipe.isExpanded = EditorGUILayout.Foldout(recipe.isExpanded,
                EquipmentInspectorLabels.WithCode("Công thức rèn", recipe.name), true);
            if (!recipe.isExpanded) return;

            using var indent = new EditorGUI.IndentLevelScope();
            EditorGUILayout.PropertyField(recipe.FindPropertyRelative(nameof(CraftingRecipe.enabled)), EnabledLabel);
            EditorGUILayout.PropertyField(recipe.FindPropertyRelative(nameof(CraftingRecipe.requiredFragments)), FragmentsLabel);
            EditorGUILayout.PropertyField(recipe.FindPropertyRelative(nameof(CraftingRecipe.materials)), MaterialsLabel, true);
        }
    }

    [CustomPropertyDrawer(typeof(MaterialCost))]
    internal sealed class EquipmentMaterialCostDrawer : PropertyDrawer
    {
        private static readonly GUIContent MaterialLabel =
            EquipmentInspectorLabels.WithCode("Loại nguyên liệu", nameof(MaterialCost.material));
        private static readonly GUIContent AmountLabel =
            EquipmentInspectorLabels.WithCode("Số lượng", nameof(MaterialCost.amount));

        private static float Line => EditorGUIUtility.singleLineHeight;
        private static float Step => Line + EditorGUIUtility.standardVerticalSpacing;

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) =>
            property.isExpanded ? Line + 2 * Step : Line;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            label = EditorGUI.BeginProperty(position, label, property);
            position.height = Line;
            property.isExpanded = EditorGUI.Foldout(position, property.isExpanded, label, true);
            if (property.isExpanded)
            {
                using var indent = new EditorGUI.IndentLevelScope();
                using var column = BilingualFields.LabelsFor(position, MaterialLabel, AmountLabel);
                position.y += Step;
                EditorGUI.PropertyField(position, property.FindPropertyRelative(nameof(MaterialCost.material)), MaterialLabel);
                position.y += Step;
                EditorGUI.PropertyField(position, property.FindPropertyRelative(nameof(MaterialCost.amount)), AmountLabel);
            }
            EditorGUI.EndProperty();
        }
    }

}
