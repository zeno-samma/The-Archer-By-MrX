#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

namespace MrX
{
    [System.Serializable]
    public class ChestSpawnData
    {
        [InspectorName("Loại rương")]
        [SerializeField] protected ChestType chestType;
        // Keep the retired ID readable in old room layouts.
        public ChestType ChestType => chestType == ChestType.Health ? ChestType.Evil : chestType;

        [InspectorName("Vị trí, góc xoay và tỉ lệ")]
        [SerializeField] protected TransformData transformData;

        public TransformData TransformData => transformData;

        public ChestSpawnData(ChestType chestType, Transform instanceTransform)
        {
            this.chestType = chestType;
            transformData = new TransformData(instanceTransform);
        }

#if UNITY_EDITOR
        public ChestSpawnData(SerializedProperty property)
        {
            chestType = (ChestType)property.FindPropertyRelative("chestType").intValue;

            transformData = new TransformData(property.FindPropertyRelative("transformData"));
        }

        public static implicit operator ChestSpawnData(SerializedProperty property)
        {
            return new ChestSpawnData(property);
        }

        public void SaveToSerializedProperty(SerializedProperty property)
        {
            property.FindPropertyRelative("chestType").intValue = (int)ChestType;
            transformData.SaveToSerializedProperty(property.FindPropertyRelative("transformData"));
        }

#endif
    }
}
