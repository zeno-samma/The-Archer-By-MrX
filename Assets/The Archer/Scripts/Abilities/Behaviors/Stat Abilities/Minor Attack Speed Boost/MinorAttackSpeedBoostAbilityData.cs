using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Minor Attack Speed Boost Ability Data", menuName = "MrX Studio/Abilities/Stat Abilities/Minor Attack Speed Boost")]
    public class MinorAttackSpeedBoostAbilityData : GenericAbilityData<MinorAttackSpeedBoostAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Stat_MinorAttackSpeedBoost;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Stat_MinorAttackSpeedBoost;
        }
    }

    [System.Serializable]
    public class MinorAttackSpeedBoostAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số tốc độ đánh (×)"), Tooltip("1 là giữ nguyên, 1.2 là đánh nhanh hơn 20%.")]
        [SerializeField] protected float attackSpeedMultiplier;
        public float AttackSpeedMultiplier => attackSpeedMultiplier;
    }
}