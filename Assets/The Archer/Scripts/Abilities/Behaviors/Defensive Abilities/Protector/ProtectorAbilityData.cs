using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Protector Ability Data", menuName = "MrX Studio/Abilities/Defensive Abilities/Protector")]
    public class ProtectorAbilityData : GenericAbilityData<ProtectorAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Defence_Protector;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Defence_Protector;
        }
    }

    [System.Serializable]
    public class ProtectorAbilityLevel : AbilityLevel
    {
        [InspectorName("Hệ số máu tối đa (×)"), Tooltip("1 là giữ nguyên, 1.2 là tăng 20%.")]
        [SerializeField] protected float maxHPMultiplier;
        public float MaxHPMultiplier => maxHPMultiplier;

        [InspectorName("Thời gian bất tử (giây)")]
        [SerializeField] protected float invincibilityDuration;
        public float InvincibilityDuration => invincibilityDuration;

        [InspectorName("Chờ giữa hai lần bất tử (giây)")]
        [SerializeField] protected float invincibilityCooldown;
        public float InvincibilityCooldown => invincibilityCooldown;
    }
}