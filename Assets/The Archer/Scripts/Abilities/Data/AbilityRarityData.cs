using UnityEngine;

namespace MrX.Abilities
{
    [System.Serializable]
    public class AbilityRarityData
    {
        [InspectorName("Phẩm chất")]
        [SerializeField] protected AbilityRarity rarity;
        public AbilityRarity Rarity => rarity;

        [InspectorName("Màu")]
        [SerializeField] protected Color color;
        public Color Color => color;

        [InspectorName("Tên hiển thị")]
        [SerializeField] protected string name;
        public string Name => name;

        [InspectorName("Trọng số dự phòng"), Tooltip("Chỉ dùng khi cả bốn trọng số trong Run Ability Roll Settings đều bằng 0.")]
        [SerializeField, Range(0, 100)] protected int chance = 100;
        public int Chance => chance;
    }
}