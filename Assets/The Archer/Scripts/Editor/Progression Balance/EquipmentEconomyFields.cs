using System.Collections.Generic;
using MrX.Crafting;
using MrX.Currency;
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
                position.y += Step;
                EditorGUI.PropertyField(position, property.FindPropertyRelative(nameof(MaterialCost.material)), MaterialLabel);
                position.y += Step;
                EditorGUI.PropertyField(position, property.FindPropertyRelative(nameof(MaterialCost.amount)), AmountLabel);
            }
            EditorGUI.EndProperty();
        }
    }

    internal static class EquipmentPriceField
    {
        private static readonly GUIContent CurrencyLabel = EquipmentInspectorLabels.WithCode("Loại tiền", "currencyId");
        private static readonly GUIContent AmountLabel = EquipmentInspectorLabels.WithCode("Số tiền", "amount");

        internal static void Draw(SerializedProperty price)
        {
            EditorGUILayout.LabelField(EquipmentInspectorLabels.WithCode("Giá cường hóa", price.name), EditorStyles.boldLabel);
            using var indent = new EditorGUI.IndentLevelScope();
            DrawCurrency(price.FindPropertyRelative("currencyId"));
            EditorGUILayout.PropertyField(price.FindPropertyRelative("amount"), AmountLabel);
        }

        private static void DrawCurrency(SerializedProperty currencyId)
        {
            var database = CurrencyCache.Database;
            if (database == null || database.Count == 0)
            {
                EditorGUILayout.PropertyField(currencyId, CurrencyLabel);
                return;
            }

            string current = currencyId.stringValue;
            var ids = new List<string>(database.Count + 1) { current };
            var labels = new List<GUIContent>(database.Count + 1)
            {
                new GUIContent(string.IsNullOrEmpty(current) ? "Chưa chọn" : current)
            };
            int selected = 0;
            for (int i = 0; i < database.Count; i++)
            {
                var currency = database.GetCurrency(i);
                if (currency == null) continue;
                if (currency.ID == current) selected = labels.Count;
                ids.Add(currency.ID);
                labels.Add(new GUIContent(currency.Name));
            }
            if (selected > 0)
            {
                ids.RemoveAt(0);
                labels.RemoveAt(0);
                selected--;
            }

            EditorGUI.BeginChangeCheck();
            int modified = EditorGUILayout.Popup(CurrencyLabel, selected, labels.ToArray());
            if (EditorGUI.EndChangeCheck() && modified >= 0 && modified < ids.Count)
                currencyId.stringValue = ids[modified];
        }
    }
}
