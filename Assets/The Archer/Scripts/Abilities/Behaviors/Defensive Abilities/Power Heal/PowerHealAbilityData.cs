using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "PowerHeal Ability Data", menuName = "MrX Studio/Abilities/Defensive Abilities/PowerHeal")]
    public class PowerHealAbilityData : GenericAbilityData<PowerHealAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Defence_PowerHeal;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Defence_PowerHeal;
        }
    }

    [System.Serializable]
    public class PowerHealAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số Sức công (×)"), Tooltip("1 là giữ nguyên, 1.2 là tăng 20%, 0.8 là giảm 20%.")]
        [SerializeField] float attackDamageMultiplier = 1f;
        public float AttackDamageMultiplier => attackDamageMultiplier;

        [InspectorName("Tỉ lệ kích hoạt"), Tooltip("Từ 0 đến 1. Ví dụ 0.25 là 25%.")]
        [SerializeField, Range(0, 1)] float chance = 0.1f;
        public float Chance => chance;
    }
}