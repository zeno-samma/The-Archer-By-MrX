using MrX.Abilities;
using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

namespace MrX
{
    [System.Serializable]
    public class TestingPreset
    {
        [InspectorName("Tên bộ")]
        [SerializeField] protected string name;
        [InspectorName("Dùng khi chơi thử trong Unity")]
        [SerializeField] protected bool enabledInEditor = false;
        [InspectorName("Dùng trong bản build"), Tooltip("Tắt trước khi phát hành, nếu không người chơi sẽ có sẵn các thẻ này.")]
        [SerializeField] protected bool enabledInBuild = false;

        public bool EnabledInEditor => enabledInEditor;
        public bool EnabledInBuild => enabledInBuild;

        [InspectorName("Thẻ có sẵn")]
        [SerializeField] List<AbilityDev> abilities = new List<AbilityDev>();
        public List<AbilityDev> Abilities => abilities;

#if UNITY_EDITOR

        public void SaveToSerializedProperty(SerializedProperty property)
        {
            var nameProperty = property.FindPropertyRelative("name");
            var enabledInEditorProperty = property.FindPropertyRelative("enabledInEditor");
            var enabledInBuildProperty = property.FindPropertyRelative("enabledInBuild");

            nameProperty.stringValue = name;
            enabledInEditorProperty.boolValue = enabledInEditor;
            enabledInBuildProperty.boolValue = enabledInBuild;

            var abilitiesProperty = property.FindPropertyRelative("abilities");
            abilitiesProperty.arraySize = abilities.Count;
            for (int i = 0; i < abilities.Count; i++)
            {
                abilities[i].SaveToSerializedProperty(abilitiesProperty.GetArrayElementAtIndex(i));
            }
        }
#endif
    }

    [System.Serializable]
    public class AbilityDev
    {
        [InspectorName("Thẻ kỹ năng")]
        public AbilityType abilityType;
        [InspectorName("Cấp thẻ"), Tooltip("Tính từ 0, nên 0 là cấp 1.")]
        public int level;

#if UNITY_EDITOR

        public void SaveToSerializedProperty(SerializedProperty property)
        {
            var abilityTypeProperty = property.FindPropertyRelative("abilityType");
            var levelProperty = property.FindPropertyRelative("level");

            abilityTypeProperty.intValue = (int)abilityType;
            levelProperty.intValue = level;
        }
#endif
    }
}

