using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Painfull Power Ability Data", menuName = "MrX Studio/Abilities/Buff Abilities/Painfull Power")]
    public class PainfulPowerAbilityData : GenericAbilityData<PainfulPowerAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Buff_PainfulPower;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Buff_PainfulPower;
        }
    }

    [System.Serializable]
    public class PainfulPowerAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số Sức công (×)"), Tooltip("1 là giữ nguyên, 1.2 là tăng 20%, 0.8 là giảm 20%.")]
        [SerializeField] protected float attackDamageMultiplier;
        public float AttackDamageMultiplier => attackDamageMultiplier;

        [InspectorName("Thời gian hiệu lực (giây)")]
        [SerializeField] protected float abilityDuration;
        public float AbilityDuration => abilityDuration;
    }
 }