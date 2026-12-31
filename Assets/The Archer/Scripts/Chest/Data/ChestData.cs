using UnityEngine;

namespace MrX
{
    [System.Serializable]
    public class ChestData 
    {
        [InspectorName("Loại rương")]
        [SerializeField] protected ChestType chestType;
        public ChestType ChestType => chestType;

        [InspectorName("Mô hình rương")]
        [SerializeField] protected GameObject chestPrefab;
        public GameObject ChestPrefab => chestPrefab;
    }
}