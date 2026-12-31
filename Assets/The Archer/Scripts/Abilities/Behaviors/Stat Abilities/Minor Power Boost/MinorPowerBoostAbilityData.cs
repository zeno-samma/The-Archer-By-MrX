using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Minor Power Boost Ability Data", menuName = "MrX Studio/Abilities/Stat Abilities/Minor Power Boost")]
    public class MinorPowerBoostAbilityData : GenericAbilityData<MinorPowerBoostAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Stat_MinorPowerBoost;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Stat_MinorPowerBoost;
        }
    }

    [System.Serializable]
    public class MinorPowerBoostAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số Sức công (×)"), Tooltip("1 là giữ nguyên, 1.2 là tăng 20%, 0.8 là giảm 20%.")]
        [SerializeField] protected float attackDamageMultiplier;
        public float AttackDamageMultiplier => attackDamageMultiplier;
    }
}