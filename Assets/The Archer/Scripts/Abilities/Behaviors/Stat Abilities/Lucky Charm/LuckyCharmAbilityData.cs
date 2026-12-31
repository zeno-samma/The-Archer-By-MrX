using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Lucky Charm Ability Data", menuName = "MrX Studio/Abilities/Stat Abilities/Lucky Charm")]
    public class LuckyCharmAbilityData : GenericAbilityData<LuckyCharmAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Stat_LuckyCharm;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Stat_LuckyCharm;
        }
    }

    [System.Serializable]
    public class LuckyCharmAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số máu tối đa (×)"), Tooltip("1 là giữ nguyên, 1.2 là tăng 20%.")]
        [SerializeField] protected float maxHPMultiplier = 1.1f;
        public float MaxHPMultiplier => maxHPMultiplier;

        [InspectorName("Tỉ lệ kích hoạt"), Tooltip("Từ 0 đến 1. Ví dụ 0.25 là 25%.")]
        [SerializeField, Range(0, 1)] protected float chance = 0.1f;
        public float Chance => chance;
    }
}