using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Minor Health Boost Ability Data", menuName = "MrX Studio/Abilities/Stat Abilities/Minor Health Boost")]
    public class MinorHealthBoostAbilityData : GenericAbilityData<MinorHealthBoostAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Stat_MinorHealthBoost;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Stat_MinorHealthBoost;
        }
    }

    [System.Serializable]
    public class MinorHealthBoostAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số máu tối đa (×)"), Tooltip("1 là giữ nguyên, 1.2 là tăng 20%.")]
        [SerializeField] protected float maxHPMultiplier;
        public float MaxHPMultiplier => maxHPMultiplier;
    }
}