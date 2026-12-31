using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Close Combat Ability Data", menuName = "MrX Studio/Abilities/Weapon Abilities/Close Combat")]
    public class CloseCombatAbilityData : GenericAbilityData<CloseCombatAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Weapon_CloseCombat;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Weapon_CloseCombat;
        }
    }

    [System.Serializable]
    public class CloseCombatAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số tầm bắn (×)"), Tooltip("1 là giữ nguyên.")]
        [SerializeField] protected float arrowRangeMultiplier;
        public float ArrowRangeMultiplier => arrowRangeMultiplier;

        [InspectorName("Hệ số tốc độ đánh (×)"), Tooltip("1 là giữ nguyên, 1.2 là đánh nhanh hơn 20%.")]
        [SerializeField] protected float attackSpeedMultiplier;
        public float AttackSpeedMultiplier => attackSpeedMultiplier;

        [InspectorName("Hệ số Sức công (×)"), Tooltip("1 là giữ nguyên, 1.2 là tăng 20%, 0.8 là giảm 20%.")]
        [SerializeField] protected float attackDamageMultiplier;
        public float AttackDamageMultiplier => attackDamageMultiplier;
    }
}