using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Combo Ability Data", menuName = "MrX Studio/Abilities/Buff Abilities/Combo")]
    public class ComboAbilityData : GenericAbilityData<ComboAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Buff_Combo;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Buff_Combo;
        }
    }

    [System.Serializable]
    public class ComboAbilityLevel : AbilityLevel
    {
        [InspectorName("Thời gian hiệu lực (giây)")]
        [SerializeField] protected float abilityDuration;
        public float AbilityDuration => abilityDuration;

        [InspectorName("Sức công tăng thêm mỗi quái hạ")]
        [SerializeField] protected float attackDamageMultiplierPerEnemyKilled;
        public float AttackDamageMultiplierPerEnemyKilled => attackDamageMultiplierPerEnemyKilled;

        [InspectorName("Trần hệ số Sức công (×)"), Tooltip("Hạ thêm quái cũng không vượt mức này.")]
        [SerializeField] protected float maxAttackDamageMultiplier;
        public float MaxAttackDamageMultiplier => maxAttackDamageMultiplier;
    }
}