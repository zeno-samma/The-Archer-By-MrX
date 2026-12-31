using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Major Health Boost Ability Data", menuName = "MrX Studio/Abilities/Stat Abilities/Major Health Boost")]
    public class MajorHealthBoostAbilityData : GenericAbilityData<MajorHealthBoostAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Stat_MajorHealthBoost;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Stat_MajorHealthBoost;
        }
    }

    [System.Serializable]
    public class MajorHealthBoostAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số máu tối đa (×)"), Tooltip("1 là giữ nguyên, 1.2 là tăng 20%.")]
        [SerializeField] protected float maxHPMultiplier;
        public float MaxHPMultiplier => maxHPMultiplier;
    }
}