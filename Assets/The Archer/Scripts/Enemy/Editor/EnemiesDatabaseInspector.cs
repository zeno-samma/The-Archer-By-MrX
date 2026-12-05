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
            if (serializedObject.isEditingMultipleObjects)
            {
                DrawDefaultInspector();
                return;
            }

            serializedObject.Update();
            var enemies = serializedObject.FindProperty("enemies");
            editList = EditorGUILayout.Foldout(editList, "Quản lý danh sách", true);
            if (editList || enemies.arraySize == 0)
            {
                EditorGUILayout.PropertyField(enemies, new GUIContent("Danh sách quái và boss"), true);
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
            selectedIndex = EditorGUILayout.Popup("Chọn quái hoặc boss",
                Mathf.Clamp(selectedIndex, 0, names.Length - 1), names);
            var enemy = enemies.GetArrayElementAtIndex(selectedIndex);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Chỉ số riêng", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Cộng trực tiếp vào chỉ số nền. Nhập số âm để giảm chỉ số.",
                EditorStyles.wordWrappedMiniLabel);
            DrawBonuses(enemy.FindPropertyRelative("statBonuses"));

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Thông tin và vật phẩm rơi", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(enemy.FindPropertyRelative("name"), new GUIContent("Tên"));
            EditorGUILayout.PropertyField(enemy.FindPropertyRelative("prefab"), new GUIContent("Prefab"));
            EditorGUILayout.PropertyField(enemy.FindPropertyRelative("enemyType"), new GUIContent("Loại"));
            EditorGUILayout.PropertyField(enemy.FindPropertyRelative("isBoss"), new GUIContent("Là boss"));
            EditorGUILayout.PropertyField(enemy.FindPropertyRelative("bossChestRewards"), new GUIContent("Rương boss"));
            EditorGUILayout.PropertyField(enemy.FindPropertyRelative("drops"), new GUIContent("Vật phẩm rơi"), true);
            serializedObject.ApplyModifiedProperties();
        }

        private static void DrawBonuses(SerializedProperty bonuses)
        {
            EditorGUILayout.PropertyField(bonuses.FindPropertyRelative("maxHealth"));
            EditorGUILayout.PropertyField(bonuses.FindPropertyRelative("damage"));
            EditorGUILayout.PropertyField(bonuses.FindPropertyRelative("recoveryPerTick"));
            EditorGUILayout.PropertyField(bonuses.FindPropertyRelative("accuracy"));
            EditorGUILayout.PropertyField(bonuses.FindPropertyRelative("defence"));

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Điểm kháng", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(bonuses.FindPropertyRelative("physicalResistance"));
            EditorGUILayout.PropertyField(bonuses.FindPropertyRelative("poisonResistance"));
            EditorGUILayout.PropertyField(bonuses.FindPropertyRelative("coldResistance"));
            EditorGUILayout.PropertyField(bonuses.FindPropertyRelative("fireResistance"));
            EditorGUILayout.PropertyField(bonuses.FindPropertyRelative("shockResistance"));
        }
    }
}
