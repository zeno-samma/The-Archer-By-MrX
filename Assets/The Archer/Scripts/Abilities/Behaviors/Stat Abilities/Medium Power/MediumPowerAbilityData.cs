using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Medium Power Ability Data", menuName = "MrX Studio/Abilities/Stat Abilities/Medium Power")]
    public class MediumPowerAbilityData : GenericAbilityData<MediumPowerAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Stat_MediumPower;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Stat_MediumPower;
        }
    }

    [System.Serializable]
    public class MediumPowerAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số Sức công (×)"), Tooltip("1 là giữ nguyên, 1.2 là tăng 20%, 0.8 là giảm 20%.")]
        [SerializeField] protected float attackDamageMultiplier = 1.25f;
        public float AttackDamageMultiplier => attackDamageMultiplier;
    }
}