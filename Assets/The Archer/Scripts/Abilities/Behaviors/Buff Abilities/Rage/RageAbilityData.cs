using UnityEngine;

namespace MrX.Abilities
{
    [CreateAssetMenu(fileName = "Rage Ability Data", menuName = "MrX Studio/Abilities/Buff Abilities/Rage")]
    public class RageAbilityData : GenericAbilityData<RageAbilityLevel>
    {
        protected virtual void Awake()
        {
            type = AbilityType.Buff_Rage;
        }

        protected virtual void OnValidate()
        {
            type = AbilityType.Buff_Rage;
        }
    }

    [System.Serializable]
    public class RageAbilityLevel : AbilityLevel
    {
        [InspectorName("Kích hoạt khi máu còn từ mức này trở xuống"), Tooltip("Từ 0 đến 1. Ví dụ 0.3 là khi còn 30% máu.")]
        [SerializeField, Range(0f, 1f)] protected float abilityStartHpProportion;
        public float AbilityStartHpProportion => abilityStartHpProportion;

        [InspectorName("Hệ số Sức công (×)"), Tooltip("1 là giữ nguyên, 1.2 là tăng 20%, 0.8 là giảm 20%.")]
        [SerializeField] protected float attackDamageMultiplier;
        public float AttackDamageMultiplier => attackDamageMultiplier;

        [InspectorName("Hệ số tốc độ đánh (×)"), Tooltip("1 là giữ nguyên, 1.2 là đánh nhanh hơn 20%.")]
        [SerializeField] protected float attackSpeedMultiplier;
        public float AttackSpeedMultiplier => attackSpeedMultiplier;
    }
}