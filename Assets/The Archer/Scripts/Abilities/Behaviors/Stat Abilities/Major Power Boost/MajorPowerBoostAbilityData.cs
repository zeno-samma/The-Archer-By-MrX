using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Major Power Boost Ability Data", menuName = "MrX Studio/Abilities/Stat Abilities/Major Power Boost")]
    public class MajorPowerBoostAbilityData : GenericAbilityData<MajorPowerBoostAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Stat_MajorPowerBoost;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Stat_MajorPowerBoost;
        }
    }

    [System.Serializable]
    public class MajorPowerBoostAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số Sức công (×)"), Tooltip("1 là giữ nguyên, 1.2 là tăng 20%, 0.8 là giảm 20%.")]
        [SerializeField] protected float attackDamageMultiplier;
        public float AttackDamageMultiplier => attackDamageMultiplier;
    }
}