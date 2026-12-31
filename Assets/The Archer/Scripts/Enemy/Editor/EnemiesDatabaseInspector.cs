using MrX.EditorTools;
using UnityEditor;
using UnityEngine;

namespace MrX.Enemy
{
    [CustomEditor(typeof(EnemiesDatabase)), CanEditMultipleObjects]
    internal sealed class EnemiesDatabaseInspector : Editor
    {
        private int selectedIndex;
        private bool editList;

        public override void OnInspectorGUI()
        {
            using var labelColumn = BilingualFields.WideLabels();
            if (serializedObject.isEditingMultipleObjects)
            {
                BilingualFields.DrawAll(serializedObject);
                return;
            }

            serializedObject.Update();
            var enemies = serializedObject.FindProperty("enemies");
            editList = EditorGUILayout.Foldout(editList, "Manage List · Quản lý danh sách", true);
            if (editList || enemies.arraySize == 0)
            {
                BilingualFields.Field(enemies);
                serializedObject.ApplyModifiedProperties();
                return;
            }

            var names = new string[enemies.arraySize];
            for (int i = 0; i < names.Length; i++)
            {
                var entry = enemies.GetArrayElementAtIndex(i);
                string name = entry.FindPropertyRelative("name").stringValue;
                names[i] = string.IsNullOrWhiteSpace(name) ? $"Mục {i + 1}" : name;
            }
            selectedIndex = EditorGUILayout.Popup("Enemy Or Boss · Chọn quái hoặc boss",
                Mathf.Clamp(selectedIndex, 0, names.Length - 1), names);
            var enemy = enemies.GetArrayElementAtIndex(selectedIndex);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Own Stats · Chỉ số riêng", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Cộng trực tiếp vào chỉ số nền. Nhập số âm để giảm chỉ số.",
                EditorStyles.wordWrappedMiniLabel);
            DrawBonuses(enemy.FindPropertyRelative("statBonuses"));

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Info And Drops · Thông tin và vật phẩm rơi", EditorStyles.boldLabel);
            BilingualFields.Field(enemy.FindPropertyRelative("name"));
            BilingualFields.Field(enemy.FindPropertyRelative("prefab"));
            BilingualFields.Field(enemy.FindPropertyRelative("enemyType"));
            BilingualFields.Field(enemy.FindPropertyRelative("isBoss"));
            BilingualFields.Field(enemy.FindPropertyRelative("bossChestRewards"));
            BilingualFields.Field(enemy.FindPropertyRelative("drops"));
            serializedObject.ApplyModifiedProperties();
        }

        private static void DrawBonuses(SerializedProperty bonuses)
        {
            BilingualFields.Field(bonuses.FindPropertyRelative("maxHealth"));
            BilingualFields.Field(bonuses.FindPropertyRelative("damage"));
            BilingualFields.Field(bonuses.FindPropertyRelative("recoveryPerTick"));
            BilingualFields.Field(bonuses.FindPropertyRelative("accuracy"));
            BilingualFields.Field(bonuses.FindPropertyRelative("defence"));

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Resistances · Điểm kháng", EditorStyles.boldLabel);
            BilingualFields.Field(bonuses.FindPropertyRelative("physicalResistance"));
            BilingualFields.Field(bonuses.FindPropertyRelative("poisonResistance"));
            BilingualFields.Field(bonuses.FindPropertyRelative("coldResistance"));
            BilingualFields.Field(bonuses.FindPropertyRelative("fireResistance"));
            BilingualFields.Field(bonuses.FindPropertyRelative("shockResistance"));
        }
    }
}
